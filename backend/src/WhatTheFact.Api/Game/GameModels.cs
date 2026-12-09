using WhatTheFact.Data.Entities;

namespace WhatTheFact.Api.Game;

public enum GamePhase { Lobby, Question, Reveal, Finished }

/// <summary>
/// What and how the room plays. Questions come from one shared pool, narrowed by categories, tags and level.
/// </summary>
/// <param name="CategoryIds">Empty = every category.</param>
/// <param name="TagIds">
/// Narrows the categories they belong to: a category with selected tags plays only those tags,
/// a category without selected tags plays all of them. A tag's category counts as selected.
/// </param>
public sealed record GameSettings(
    int QuestionCount = GameSettings.DefaultQuestions,
    IReadOnlyList<Guid>? CategoryIds = null,
    IReadOnlyList<Guid>? TagIds = null,
    int LevelMin = Question.MinLevel,
    int LevelMax = Question.MaxLevel,
    int TimeLimitSeconds = 25,
    bool ShowQuestionOnPlayers = true,
    string Language = GameSettings.DefaultLanguage,
    /// <summary>
    /// Show the ranking after every question (TV and phones). Off by default: during the game everyone
    /// sees only their own points, the admin included; the standings appear with the results.
    /// </summary>
    bool ShowRanking = false,
    int AutoAdvanceDelaySeconds = 2)
{
    public const string DefaultLanguage = "pl";
    /// <summary>UI languages the room can switch to (the frontend has a translation for each).</summary>
    public static readonly string[] Languages = ["pl", "en"];

    /// <summary>Every question has the correct answer and three wrong ones.</summary>
    public const int AnswersPerQuestion = 4;
    public const int MinTime = 5, MaxTime = 300;
    public const int MinQuestions = 1, MaxQuestions = 100, DefaultQuestions = 10;
    /// <summary>More than the dictionaries will hold; stops oversized payloads.</summary>
    private const int MaxSelectedIds = 1000;

    public GameSettings Normalized()
    {
        var min = Math.Clamp(LevelMin, Question.MinLevel, Question.MaxLevel);
        var max = Math.Clamp(LevelMax, Question.MinLevel, Question.MaxLevel);
        return this with
        {
            QuestionCount = Math.Clamp(QuestionCount, MinQuestions, MaxQuestions),
            CategoryIds = Distinct(CategoryIds),
            TagIds = Distinct(TagIds),
            LevelMin = Math.Min(min, max),
            LevelMax = Math.Max(min, max),
            TimeLimitSeconds = Math.Clamp(TimeLimitSeconds, MinTime, MaxTime),
            AutoAdvanceDelaySeconds = Math.Clamp(AutoAdvanceDelaySeconds, 0, 30),
            Language = NormalizeLanguage(Language),
        };
    }

    private static Guid[] Distinct(IReadOnlyList<Guid>? ids) => [.. (ids ?? []).Distinct().Take(MaxSelectedIds)];

    /// <summary>"en-GB" → "en"; anything unsupported → the default.</summary>
    public static string NormalizeLanguage(string? language)
    {
        var code = (language ?? string.Empty).Split('-', '_')[0].Trim().ToLowerInvariant();
        return Languages.Contains(code) ? code : DefaultLanguage;
    }
}

public sealed record GameAnswerOption(Guid Id, string Text, string? ImageUrl, bool IsCorrect);

public sealed record GameQuestion(long QuestionId, string Text, string? ImageUrl, IReadOnlyList<GameAnswerOption> Answers,
    QuestionType Type = QuestionType.Text, int Level = Question.DefaultLevel, string? ImageCredit = null)
{
    public Guid CorrectAnswerId => Answers.First(a => a.IsCorrect).Id;
}

public sealed class RoomPlayer
{
    public Guid Id { get; } = Guid.NewGuid();
    public required long UserId { get; init; }
    public required string Name { get; set; }
    public int Score { get; set; }
    public bool IsSpectator { get; set; }
    /// <summary>Browser-local device id (see <see cref="GameRoom.Join"/>).</summary>
    public string? DeviceId { get; set; }
    public HashSet<string> ConnectionIds { get; } = [];
    public DateTimeOffset? DisconnectedAtUtc { get; set; }
    public bool IsConnected => ConnectionIds.Count > 0;

    public Guid? CurrentAnswerId { get; set; }
    public bool? LastAnswerCorrect { get; set; }
}

/// <summary>Error surfaced to clients; the code is an i18n key.</summary>
public sealed class GameException(string code) : Exception(code)
{
    public string Code { get; } = code;
}

public static class GameErrors
{
    public const string RoomNotFound = "errors.roomNotFound";
    public const string NotAdmin = "errors.notAdmin";
    public const string NotInRoom = "errors.notInRoom";
    public const string InvalidPhase = "errors.invalidPhase";
    public const string NoSelection = "errors.noSelection";
    public const string NoQuestions = "errors.noQuestions";
    public const string NoPlayers = "errors.noPlayers";
    public const string PlayerNotFound = "errors.playerNotFound";
    public const string RoomFull = "errors.roomFull";
    public const string InvalidName = "errors.invalidName";
    public const string TooLate = "errors.tooLate";
    public const string AlreadyAnswered = "errors.alreadyAnswered";
    public const string Spectator = "errors.spectator";
    public const string Banned = "errors.banned";
}

/// <summary>A player's final standing, as stored in the game history.</summary>
public sealed record PlayerResult(long UserId, string Name, int Score, int Rank, int PlacementPoints, int MaxPlacementPoints)
{
    /// <summary>A solo game is not a win.</summary>
    public bool IsWinner => Rank == 1 && MaxPlacementPoints > 0;
}

/// <summary>Everything the history needs about a finished game.</summary>
public sealed record GameResult(
    Guid GameId, string RoomCode, GameSettings Settings, string? Title, DateTimeOffset StartedAtUtc, DateTimeOffset FinishedAtUtc,
    int QuestionCount, int QuestionsPlayed, IReadOnlyList<PlayerResult> Players);

public static class Ranking
{
    /// <summary>
    /// Equal scores share a place (1, 2, 2, 4). Ranking points = players − place,
    /// so 4 players get 3, 2, 1, 0 and 7 players get 6 … 0.
    /// </summary>
    public static IReadOnlyList<PlayerResult> Rank(IEnumerable<(long UserId, string Name, int Score)> players)
    {
        var sorted = players.OrderByDescending(p => p.Score).ThenBy(p => p.Name, StringComparer.CurrentCulture).ToList();
        var count = sorted.Count;
        return [.. sorted.Select(p =>
        {
            var rank = 1 + sorted.Count(o => o.Score > p.Score);
            return new PlayerResult(p.UserId, p.Name, p.Score, rank, count - rank, count - 1);
        })];
    }
}

/// <summary>A player the admin blocked from this room: matched by account and by device id.</summary>
public sealed record RoomBan(Guid Id, long UserId, string? DeviceId, string Name, DateTimeOffset BannedAtUtc);
