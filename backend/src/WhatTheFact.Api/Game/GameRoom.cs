using WhatTheFact.Data.Entities;

namespace WhatTheFact.Api.Game;

/// <summary>
/// In-memory state machine of one game room. Pure logic: no I/O, time is passed in.
/// Not thread-safe by itself: callers hold <see cref="Sync"/> for every call.
/// </summary>
public sealed class GameRoom(string code, DateTimeOffset createdAtUtc, string? language = null)
{
    public const int MaxPlayers = 50;
    /// <summary>Network latency allowance after the deadline.</summary>
    public static readonly TimeSpan AnswerGrace = TimeSpan.FromMilliseconds(500);
    /// <summary>A disconnected admin hands over to the next connected player after this time.</summary>
    public static readonly TimeSpan AdminHandoverAfter = TimeSpan.FromSeconds(30);

    private readonly List<RoomPlayer> _players = [];
    private readonly List<RoomBan> _bans = [];
    private readonly HashSet<string> _hostConnections = [];
    private List<GameQuestion> _questions = [];
    private DateTimeOffset? _questionEndsAtUtc;
    private DateTimeOffset? _autoAdvanceAtUtc;
    private DateTimeOffset? _pausedAtUtc;
    private int _pausedRemainingMs;
    private Dictionary<Guid, int>? _answerCounts;
    private readonly Dictionary<int, Dictionary<Guid, bool>> _questionPoints = [];
    private int? _lastRevealedQuestionIndex;

    public object Sync { get; } = new();
    public string Code { get; } = code;
    public DateTimeOffset CreatedAtUtc { get; } = createdAtUtc;
    public DateTimeOffset LastActivityUtc { get; private set; } = createdAtUtc;
    public GamePhase Phase { get; private set; } = GamePhase.Lobby;
    /// <summary>Starts in the language of the screen that created the room; the admin can change it.</summary>
    public GameSettings Settings { get; private set; } = new GameSettings { Language = language ?? GameSettings.DefaultLanguage }.Normalized();
    public string? SelectionTitle { get; private set; }
    public Guid? AdminPlayerId { get; private set; }
    public int CurrentIndex { get; private set; } = -1;
    public bool IsPaused => _pausedAtUtc is not null;
    /// <summary>New for every started game; the key of its row in the game history.</summary>
    public Guid GameId { get; private set; }
    public DateTimeOffset? GameStartedAtUtc { get; private set; }
    public DateTimeOffset? GameFinishedAtUtc { get; private set; }
    public IReadOnlyList<RoomPlayer> Players => _players;
    public IReadOnlyList<RoomBan> Bans => _bans;
    public IReadOnlyCollection<string> HostConnections => _hostConnections;
    public GameQuestion? CurrentQuestion => CurrentIndex >= 0 && CurrentIndex < _questions.Count ? _questions[CurrentIndex] : null;
    public bool HasConnections => _hostConnections.Count > 0 || _players.Any(p => p.IsConnected);

    private IEnumerable<RoomPlayer> ActivePlayers => _players.Where(p => !p.IsSpectator && p.IsConnected);

    // ---------- connections ----------

    public void AddHostConnection(string connectionId, DateTimeOffset now)
    {
        _hostConnections.Add(connectionId);
        Touch(now);
    }

    /// <param name="deviceId">Random id the browser keeps in local storage; survives "forget me", so it backs up bans.</param>
    private HashSet<long> _audience = [];

    public RoomPlayer Join(long userId, string name, string connectionId, DateTimeOffset now, string? deviceId = null)
    {
        deviceId = NormalizeDeviceId(deviceId);
        if (IsBanned(userId, deviceId)) throw new GameException(GameErrors.Banned);
        var player = _players.FirstOrDefault(p => p.UserId == userId);
        if (player is null)
        {
            if (_players.Count >= MaxPlayers) throw new GameException(GameErrors.RoomFull);
            player = new RoomPlayer { UserId = userId, Name = name };
            _players.Add(player);
        }
        player.Name = name;
        player.DeviceId = deviceId ?? player.DeviceId;
        player.ConnectionIds.Add(connectionId);
        player.DisconnectedAtUtc = null;
        // The first player to join becomes the admin.
        if (AdminPlayerId is null || _players.All(p => p.Id != AdminPlayerId)) AdminPlayerId = player.Id;
        Touch(now);
        return player;
    }

    /// <summary>Removes a connection. Returns true when the visible state changed.</summary>
    public bool Disconnect(string connectionId, DateTimeOffset now)
    {
        if (_hostConnections.Remove(connectionId)) return false;
        var player = _players.FirstOrDefault(p => p.ConnectionIds.Contains(connectionId));
        if (player is null) return false;
        player.ConnectionIds.Remove(connectionId);
        if (!player.IsConnected) player.DisconnectedAtUtc = now;
        TryAutoReveal(now);
        return true;
    }

    public void Leave(long userId, DateTimeOffset now)
    {
        var player = PlayerByUser(userId);
        RemovePlayer(player, now);
    }

    public void ChangeName(long userId, string name, DateTimeOffset now)
    {
        PlayerByUser(userId).Name = name;
        Touch(now);
    }

    public RoomPlayer? FindPlayerByUser(long userId) => _players.FirstOrDefault(p => p.UserId == userId);

    public bool IsAdmin(long userId) => FindPlayerByUser(userId)?.Id == AdminPlayerId && AdminPlayerId is not null;

    // ---------- admin actions ----------

    public void UpdateSettings(long adminUserId, GameSettings settings, string? selectionTitle, DateTimeOffset now)
    {
        RequireAdmin(adminUserId);
        RequirePhase(GamePhase.Lobby);
        Settings = settings.Normalized();
        SelectionTitle = selectionTitle;
        Touch(now);
    }

    /// <summary>Replaces the displayed name of the selection (e.g. a category name after a language change).</summary>
    public void SetSelectionTitle(string? title)
    {
        if (title is not null) SelectionTitle = title;
    }

    /// <summary>The room's language: the TV and every phone in the room switch to it. Allowed in any phase.</summary>
    public void SetLanguage(long adminUserId, string language, DateTimeOffset now)
    {
        RequireAdmin(adminUserId);
        Settings = (Settings with { Language = language }).Normalized();
        Touch(now);
    }

    /// <summary>Starts the game with questions loaded by the caller.</summary>
    public void Start(long adminUserId, IReadOnlyList<GameQuestion> questions, DateTimeOffset now)
    {
        RequireAdmin(adminUserId);
        RequirePhase(GamePhase.Lobby);
        if (questions.Count == 0) throw new GameException(GameErrors.NoQuestions);
        foreach (var p in _players)
        {
            p.IsSpectator = false;
            p.Score = 0;
            p.LastAnswerCorrect = null;
            p.CurrentAnswerId = null;
        }
        if (!_players.Any(p => !p.IsSpectator)) throw new GameException(GameErrors.NoPlayers);
        _audience = [.. _players.Select(p => p.UserId)];
        _questions = [.. questions];
        _questionPoints.Clear();
        _lastRevealedQuestionIndex = null;
        GameId = Guid.NewGuid();
        GameStartedAtUtc = now;
        GameFinishedAtUtc = null;
        BeginQuestion(0, now);
    }

    /// <summary>
    /// Question → reveal now (skip the timer). Reveal → next question or finish.
    /// Returns true when a new question started (so the caller records history).
    /// </summary>
    public bool Next(long adminUserId, DateTimeOffset now)
    {
        RequireAdmin(adminUserId);
        switch (Phase)
        {
            case GamePhase.Question:
                Reveal(now);
                return false;
            case GamePhase.Reveal when CurrentIndex + 1 < _questions.Count:
                BeginQuestion(CurrentIndex + 1, now);
                return true;
            case GamePhase.Reveal:
                Finish(now);
                return false;
            default:
                throw new GameException(GameErrors.InvalidPhase);
        }
    }

    public bool TogglePause(long adminUserId, DateTimeOffset now)
    {
        RequireAdmin(adminUserId);
        if (Phase is not (GamePhase.Question or GamePhase.Reveal)) throw new GameException(GameErrors.InvalidPhase);
        if (_pausedAtUtc is not null)
        {
            if (Phase == GamePhase.Question) _questionEndsAtUtc = now + TimeSpan.FromMilliseconds(_pausedRemainingMs);
            else _autoAdvanceAtUtc = now + TimeSpan.FromMilliseconds(_pausedRemainingMs);
            _pausedAtUtc = null;
            Touch(now);
            return false;
        }

        _pausedAtUtc = now;
        var dueAt = Phase == GamePhase.Question ? _questionEndsAtUtc : _autoAdvanceAtUtc;
        _pausedRemainingMs = Math.Max(0, (int)((dueAt ?? now) - now).TotalMilliseconds);
        Touch(now);
        return true;
    }

    /// <summary>Changes a player's point for the latest revealed question.</summary>
    public void SetQuestionPoint(long adminUserId, Guid playerId, int questionIndex, bool correct, DateTimeOffset now)
    {
        RequireAdmin(adminUserId);
        if (Phase is GamePhase.Lobby or GamePhase.Finished || questionIndex != _lastRevealedQuestionIndex ||
            !_questionPoints.TryGetValue(questionIndex, out var questionPoints))
            throw new GameException(GameErrors.InvalidPhase);
        var player = PlayerById(playerId);
        if (player.IsSpectator) throw new GameException(GameErrors.InvalidPhase);
        var hadPoint = questionPoints.GetValueOrDefault(playerId);
        if (hadPoint != correct) player.Score = Math.Max(0, player.Score + (correct ? 1 : -1));
        questionPoints[playerId] = correct;
        if (Phase == GamePhase.Reveal && questionIndex == CurrentIndex) player.LastAnswerCorrect = correct;
        Touch(now);
    }

    public void EndGame(long adminUserId, DateTimeOffset now)
    {
        RequireAdmin(adminUserId);
        if (Phase == GamePhase.Lobby) throw new GameException(GameErrors.InvalidPhase);
        if (Phase == GamePhase.Finished) return;
        if (Phase == GamePhase.Question) Reveal(now);
        Finish(now);
    }

    public void BackToLobby(long adminUserId, DateTimeOffset now)
    {
        RequireAdmin(adminUserId);
        Phase = GamePhase.Lobby;
        CurrentIndex = -1;
        _questions = [];
        _questionPoints.Clear();
        _lastRevealedQuestionIndex = null;
        _questionEndsAtUtc = null;
        _autoAdvanceAtUtc = null;
        _pausedAtUtc = null;
        _answerCounts = null;
        foreach (var p in _players)
        {
            p.Score = 0;
            p.IsSpectator = false;
            p.CurrentAnswerId = null;
            p.LastAnswerCorrect = null;
        }
        Touch(now);
    }

    public void SetScore(long adminUserId, Guid playerId, int score, DateTimeOffset now)
    {
        RequireAdmin(adminUserId);
        if (Phase is GamePhase.Question or GamePhase.Reveal) throw new GameException(GameErrors.InvalidPhase);
        PlayerById(playerId).Score = Math.Max(0, score);
        Touch(now);
    }

    public void TransferAdmin(long adminUserId, Guid playerId, DateTimeOffset now)
    {
        RequireAdmin(adminUserId);
        AdminPlayerId = PlayerById(playerId).Id;
        Touch(now);
    }

    /// <summary>
    /// Removes a player and blocks their account and device from this room (not from other rooms).
    /// Returns their connection ids so the caller can notify them.
    /// </summary>
    public IReadOnlyList<string> Ban(long adminUserId, Guid playerId, DateTimeOffset now)
    {
        RequireAdmin(adminUserId);
        var player = PlayerById(playerId);
        if (player.Id == AdminPlayerId) throw new GameException(GameErrors.InvalidPhase);
        var connections = player.ConnectionIds.ToList();
        _bans.Add(new RoomBan(player.Id, player.UserId, player.DeviceId, player.Name, now));
        RemovePlayer(player, now);
        return connections;
    }

    /// <summary>Lifts a ban; the player may join again (with a score of 0).</summary>
    public void Unban(long adminUserId, Guid banId, DateTimeOffset now)
    {
        RequireAdmin(adminUserId);
        if (_bans.RemoveAll(b => b.Id == banId) == 0) throw new GameException(GameErrors.PlayerNotFound);
        Touch(now);
    }

    // ---------- player actions ----------

    public void SubmitAnswer(long userId, int questionIndex, Guid answerId, DateTimeOffset now)
    {
        var player = PlayerByUser(userId);
        if (player.IsSpectator) throw new GameException(GameErrors.Spectator);
        if (IsPaused) throw new GameException(GameErrors.TooLate);
        if (Phase != GamePhase.Question || questionIndex != CurrentIndex) throw new GameException(GameErrors.TooLate);
        if (_questionEndsAtUtc is { } ends && now > ends + AnswerGrace) throw new GameException(GameErrors.TooLate);
        if (player.CurrentAnswerId is not null) throw new GameException(GameErrors.AlreadyAnswered);
        if (CurrentQuestion!.Answers.All(a => a.Id != answerId)) throw new GameException(GameErrors.InvalidPhase);
        player.CurrentAnswerId = answerId;
        Touch(now);
        TryAutoReveal(now);
    }

    // ---------- time ----------

    /// <summary>Called periodically. Returns true when the visible state changed.</summary>
    public bool Tick(DateTimeOffset now)
    {
        var changed = false;
        if (_pausedAtUtc is null && Phase == GamePhase.Question && _questionEndsAtUtc is { } ends && now >= ends)
        {
            Reveal(now);
            changed = true;
        }
        else if (_pausedAtUtc is null && Phase == GamePhase.Reveal && _autoAdvanceAtUtc is { } advanceAt && now >= advanceAt)
        {
            if (CurrentIndex + 1 < _questions.Count) BeginQuestion(CurrentIndex + 1, now);
            else Finish(now);
            changed = true;
        }
        var admin = _players.FirstOrDefault(p => p.Id == AdminPlayerId);
        if (admin is { IsConnected: false, DisconnectedAtUtc: { } since } && now - since >= AdminHandoverAfter)
        {
            var next = _players.FirstOrDefault(p => p.IsConnected);
            if (next is not null)
            {
                AdminPlayerId = next.Id;
                changed = true;
            }
        }
        return changed;
    }

    // ---------- snapshots ----------

    public RoomSnapshot SnapshotFor(RoomPlayer? viewer, DateTimeOffset now)
    {
        var isHost = viewer is null;
        var question = CurrentQuestion;
        var reveal = Phase is GamePhase.Reveal or GamePhase.Finished && question is not null;
        QuestionDto? questionDto = null;
        if (question is not null && Phase is GamePhase.Question or GamePhase.Reveal)
        {
            var hideContent = !isHost && !Settings.ShowQuestionOnPlayers;
            var remaining = Phase == GamePhase.Question
                ? TimeSpan.FromMilliseconds(IsPaused ? _pausedRemainingMs : Math.Max(0, (int)((_questionEndsAtUtc ?? now) - now).TotalMilliseconds))
                : TimeSpan.Zero;
            questionDto = new QuestionDto(
                CurrentIndex, _questions.Count,
                hideContent ? null : question.Text,
                hideContent ? null : question.ImageUrl,
                // Picture answers keep their caption (the answer itself!) until the reveal.
                [.. question.Answers.Select(a => new AnswerDto(a.Id,
                    hideContent || (question.Type == QuestionType.ImageAnswers && !reveal) ? null : a.Text,
                    hideContent ? null : a.ImageUrl))],
                Phase == GamePhase.Question && !IsPaused ? _questionEndsAtUtc : null,
                (int)remaining.TotalMilliseconds,
                Settings.TimeLimitSeconds,
                reveal ? question.CorrectAnswerId : null,
                reveal ? _answerCounts : null,
                question.Type,
                question.Level,
                hideContent ? null : question.ImageCredit);
        }

        // Hidden ranking: during the game nobody (not the TV, not the admin) sees how the others are doing.
        var hideStandings = !Settings.ShowRanking && Phase is GamePhase.Question or GamePhase.Reveal;
        var viewerIsAdmin = !isHost && viewer!.Id == AdminPlayerId;
        var players = _players
            .Select(p =>
            {
                var visible = !hideStandings || (!isHost && p.Id == viewer!.Id);
                bool? lastQuestionPoint = viewerIsAdmin && _lastRevealedQuestionIndex is { } lastIndex &&
                    _questionPoints.TryGetValue(lastIndex, out var points) && points.TryGetValue(p.Id, out var earned)
                        ? earned : null;
                return new PlayerDto(p.Id, p.Name, visible ? p.Score : null, p.Id == AdminPlayerId, p.IsConnected, p.IsSpectator,
                    Phase == GamePhase.Question && p.CurrentAnswerId is not null,
                    Phase == GamePhase.Reveal && (visible || viewerIsAdmin) ? p.LastAnswerCorrect : null,
                    lastQuestionPoint);
            })
            .ToList();

        var viewerDto = isHost
            ? new ViewerDto(ViewerRole.Host, null, false, false, null)
            : new ViewerDto(ViewerRole.Player, viewer!.Id, viewerIsAdmin, viewer.IsSpectator,
                Phase is GamePhase.Question or GamePhase.Reveal ? viewer.CurrentAnswerId : null);

        // Only the admin manages bans; nobody else needs the list.
        IReadOnlyList<BannedDto> banned = viewerIsAdmin ? [.. _bans.Select(b => new BannedDto(b.Id, b.Name))] : [];

        return new RoomSnapshot(Code, Phase, now, Settings, SelectionTitle, players, questionDto, viewerDto, IsPaused,
            viewerIsAdmin ? _lastRevealedQuestionIndex : null,
            AnsweredCount: ActivePlayers.Count(p => p.CurrentAnswerId is not null),
            ActivePlayerCount: ActivePlayers.Count(),
            Banned: banned);
    }

    /// <summary>Final standings of the finished game (spectators excluded), or null while it is not finished.</summary>
    public GameResult? FinalResult()
    {
        if (Phase != GamePhase.Finished || GameStartedAtUtc is null || GameFinishedAtUtc is null) return null;
        var players = Ranking.Rank(_players.Where(p => !p.IsSpectator).Select(p => (p.UserId, p.Name, p.Score)));
        return new GameResult(GameId, Code, Settings, SelectionTitle, GameStartedAtUtc.Value, GameFinishedAtUtc.Value,
            _questions.Count, Math.Min(CurrentIndex + 1, _questions.Count), players);
    }

    /// <summary>Users who will see the current question (for question history).</summary>
    /// <summary>
    /// The players the game was started with. Only they get question history recorded; players who join
    /// later are neither counted nor recorded, so their history never affects the questions of this game.
    /// </summary>
    public IReadOnlyList<long> GameAudienceUserIds => [.. _audience];

    // ---------- internals ----------

    private bool IsBanned(long userId, string? deviceId)
        => _bans.Any(b => b.UserId == userId || (deviceId is not null && b.DeviceId == deviceId));

    private static string? NormalizeDeviceId(string? deviceId)
        => string.IsNullOrWhiteSpace(deviceId) || deviceId.Length > 64 ? null : deviceId.Trim();

    private void BeginQuestion(int index, DateTimeOffset now)
    {
        CurrentIndex = index;
        Phase = GamePhase.Question;
        _answerCounts = null;
        _autoAdvanceAtUtc = null;
        _pausedAtUtc = null;
        foreach (var p in _players)
        {
            p.CurrentAnswerId = null;
            p.LastAnswerCorrect = null;
        }
        _questionEndsAtUtc = now + TimeSpan.FromSeconds(Settings.TimeLimitSeconds);
        Touch(now);
    }

    private void Reveal(DateTimeOffset now)
    {
        var question = CurrentQuestion!;
        var correct = question.CorrectAnswerId;
        _answerCounts = question.Answers.ToDictionary(a => a.Id, _ => 0);
        var questionPoints = new Dictionary<Guid, bool>();
        foreach (var p in _players.Where(p => !p.IsSpectator))
        {
            if (p.CurrentAnswerId is { } answer && _answerCounts.ContainsKey(answer)) _answerCounts[answer]++;
            p.LastAnswerCorrect = p.CurrentAnswerId == correct;
            // Scoring: 1 point per correct answer, 0 when wrong or out of time.
            if (p.LastAnswerCorrect == true) p.Score += 1;
            questionPoints[p.Id] = p.LastAnswerCorrect == true;
        }
        _questionPoints[CurrentIndex] = questionPoints;
        _lastRevealedQuestionIndex = CurrentIndex;
        Phase = GamePhase.Reveal;
        _questionEndsAtUtc = null;
        _autoAdvanceAtUtc = now + TimeSpan.FromSeconds(Settings.AutoAdvanceDelaySeconds);
        Touch(now);
    }

    private void Finish(DateTimeOffset now)
    {
        Phase = GamePhase.Finished;
        GameFinishedAtUtc = now;
        _autoAdvanceAtUtc = null;
        _questionEndsAtUtc = null;
        _pausedAtUtc = null;
        Touch(now);
    }

    private void TryAutoReveal(DateTimeOffset now)
    {
        if (Phase != GamePhase.Question) return;
        var active = ActivePlayers.ToList();
        if (active.Count > 0 && active.All(p => p.CurrentAnswerId is not null)) Reveal(now);
    }

    private void RemovePlayer(RoomPlayer player, DateTimeOffset now)
    {
        _players.Remove(player);
        if (AdminPlayerId == player.Id)
            AdminPlayerId = (_players.FirstOrDefault(p => p.IsConnected) ?? _players.FirstOrDefault())?.Id;
        TryAutoReveal(now);
        Touch(now);
    }

    private RoomPlayer RequireAdmin(long userId)
    {
        var player = PlayerByUser(userId);
        if (player.Id != AdminPlayerId) throw new GameException(GameErrors.NotAdmin);
        return player;
    }

    private void RequirePhase(GamePhase phase)
    {
        if (Phase != phase) throw new GameException(GameErrors.InvalidPhase);
    }

    private RoomPlayer PlayerByUser(long userId)
        => FindPlayerByUser(userId) ?? throw new GameException(GameErrors.NotInRoom);

    private RoomPlayer PlayerById(Guid playerId)
        => _players.FirstOrDefault(p => p.Id == playerId) ?? throw new GameException(GameErrors.PlayerNotFound);

    private void Touch(DateTimeOffset now) => LastActivityUtc = now;
}
