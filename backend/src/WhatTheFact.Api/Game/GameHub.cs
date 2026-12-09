using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using WhatTheFact.Api.Auth;

namespace WhatTheFact.Api.Game;

/// <summary>
/// Real-time game channel. The host screen (TV) calls <see cref="CreateRoom"/> or <see cref="WatchRoom"/>;
/// phones call <see cref="JoinRoom"/>. Every change is followed by a per-connection <c>roomState</c> push.
/// </summary>
[Authorize]
public sealed class GameHub(RoomRegistry rooms, GameNotifier notifier, IServiceScopeFactory scopes,
    TimeProvider clock, ILogger<GameHub> logger) : Hub
{
    private long UserId => Context.User!.GetUserId();
    private DateTimeOffset Now => clock.GetUtcNow();

    // ---------- host screen ----------

    /// <param name="language">The TV's language; the room starts in it and the admin can change it.</param>
    public async Task<string> CreateRoom(string? language)
    {
        await LeaveCurrentRoomAsync();
        var room = rooms.Create(language);
        lock (room.Sync) room.AddHostConnection(Context.ConnectionId, Now);
        rooms.Bind(Context.ConnectionId, room.Code);
        await notifier.BroadcastAsync(room);
        return room.Code;
    }

    /// <summary>Re-attaches a host screen after a reload or reconnect.</summary>
    public async Task<string> WatchRoom(string code)
    {
        var room = rooms.Get(code);
        await LeaveCurrentRoomAsync(except: room);
        lock (room.Sync) room.AddHostConnection(Context.ConnectionId, Now);
        rooms.Bind(Context.ConnectionId, room.Code);
        await notifier.BroadcastAsync(room);
        return room.Code;
    }

    // ---------- players ----------

    /// <param name="deviceId">Random id the browser keeps in local storage; used to enforce bans.</param>
    public async Task<string> JoinRoom(string code, string displayName, string? deviceId)
    {
        var name = DisplayNames.Normalize(displayName) ?? throw new HubException(GameErrors.InvalidName);
        var room = rooms.Get(code);
        await LeaveCurrentRoomAsync(except: room);
        Run(room, r => r.Join(UserId, name, Context.ConnectionId, Now, deviceId));
        rooms.Bind(Context.ConnectionId, room.Code);
        await notifier.BroadcastAsync(room);
        return room.Code;
    }

    public async Task LeaveRoom()
    {
        var room = rooms.Unbind(Context.ConnectionId);
        if (room is null) return;
        Run(room, r => r.Leave(UserId, Now));
        await notifier.BroadcastAsync(room);
    }

    public Task SubmitAnswer(int questionIndex, Guid answerId)
        => Mutate(r => r.SubmitAnswer(UserId, questionIndex, answerId, Now));

    /// <summary>Shows a new name in the room (the account name is changed over HTTP).</summary>
    public Task ChangeName(string displayName)
    {
        var name = DisplayNames.Normalize(displayName) ?? throw new HubException(GameErrors.InvalidName);
        return Mutate(r => r.ChangeName(UserId, name, Now));
    }

    // ---------- admin ----------

    public async Task UpdateSettings(GameSettings settings)
    {
        var room = CurrentRoom();
        var normalized = settings.Normalized();
        Run(room, r => { if (!r.IsAdmin(UserId)) throw new GameException(GameErrors.NotAdmin); });
        await using var scope = scopes.CreateAsyncScope();
        var title = await scope.ServiceProvider.GetRequiredService<QuestionProvider>()
            .ResolveTitleAsync(normalized, Context.ConnectionAborted);
        await Mutate(r => r.UpdateSettings(UserId, normalized, title, Now));
    }

    public async Task StartGame()
    {
        var room = CurrentRoom();
        GameSettings settings = null!;
        IReadOnlyList<long> userIds = [];
        Run(room, r =>
        {
            if (!r.IsAdmin(UserId)) throw new GameException(GameErrors.NotAdmin);
            if (r.Phase != GamePhase.Lobby) throw new GameException(GameErrors.InvalidPhase);
            settings = r.Settings;
            userIds = [.. r.Players.Select(p => p.UserId)];
        });
        await using var scope = scopes.CreateAsyncScope();
        var provider = scope.ServiceProvider.GetRequiredService<QuestionProvider>();
        var questions = await provider.LoadAsync(settings, userIds, Context.ConnectionAborted);

        await Mutate(r => r.Start(UserId, questions, Now));
        await RecordCurrentQuestionAsync(room);
    }

    public async Task NextQuestion()
    {
        var room = CurrentRoom();
        var started = false;
        Run(room, r => started = r.Next(UserId, Now));
        await SaveResultIfFinishedAsync(room);
        await notifier.BroadcastAsync(room);
        if (started) await RecordCurrentQuestionAsync(room);
    }

    public Task TogglePause() => Mutate(r => r.TogglePause(UserId, Now));
    public Task SetQuestionPoint(Guid playerId, int questionIndex, bool correct)
        => MutateAndSave(r => r.SetQuestionPoint(UserId, playerId, questionIndex, correct, Now));

    public async Task SetLanguage(string language)
    {
        var room = CurrentRoom();
        var settings = Run(room, r =>
        {
            r.SetLanguage(UserId, language, Now);
            return r.Settings;
        });
        // Category names are translated: show the selection in the new language.
        await using (var scope = scopes.CreateAsyncScope())
        {
            var title = await scope.ServiceProvider.GetRequiredService<QuestionProvider>()
                .ResolveTitleAsync(settings, Context.ConnectionAborted);
            Run(room, r => r.SetSelectionTitle(title));
        }
        await notifier.BroadcastAsync(room);
    }
    public Task EndGame() => MutateAndSave(r => r.EndGame(UserId, Now));
    public Task BackToLobby() => Mutate(r => r.BackToLobby(UserId, Now));
    // On the results screen a score edit rewrites the saved standings.
    public Task SetScore(Guid playerId, int score) => MutateAndSave(r => r.SetScore(UserId, playerId, score, Now));
    public Task TransferAdmin(Guid playerId) => Mutate(r => r.TransferAdmin(UserId, playerId, Now));

    public Task UnbanPlayer(Guid banId) => Mutate(r => r.Unban(UserId, banId, Now));

    public async Task BanPlayer(Guid playerId)
    {
        var room = CurrentRoom();
        var connections = Run(room, r => r.Ban(UserId, playerId, Now));
        foreach (var connection in connections) rooms.Unbind(connection);
        await notifier.NotifyBannedAsync(connections);
        await notifier.BroadcastAsync(room);
    }

    // ---------- lifecycle ----------

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var room = rooms.Unbind(Context.ConnectionId);
        if (room is not null)
        {
            bool changed;
            lock (room.Sync) changed = room.Disconnect(Context.ConnectionId, Now);
            if (changed) await notifier.BroadcastAsync(room);
        }
        await base.OnDisconnectedAsync(exception);
    }

    // ---------- helpers ----------

    private GameRoom CurrentRoom()
        => rooms.ForConnection(Context.ConnectionId) ?? throw new HubException(GameErrors.NotInRoom);

    private async Task Mutate(Action<GameRoom> action)
    {
        var room = CurrentRoom();
        Run(room, action);
        await notifier.BroadcastAsync(room);
    }

    /// <summary>Like <see cref="Mutate"/>, but stores the game first when it is finished, so stats are fresh when phones see the results.</summary>
    private async Task MutateAndSave(Action<GameRoom> action)
    {
        var room = CurrentRoom();
        Run(room, action);
        await SaveResultIfFinishedAsync(room);
        await notifier.BroadcastAsync(room);
    }

    private async Task SaveResultIfFinishedAsync(GameRoom room)
    {
        GameResult? result;
        lock (room.Sync) result = room.FinalResult();
        if (result is null) return;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<GameHistoryService>().SaveAsync(result, CancellationToken.None);
        }
        catch (Exception ex)
        {
            // History is best-effort: the results screen must show even if the database hiccups.
            logger.LogWarning(ex, "Could not save game {GameId} of room {Code}", result.GameId, room.Code);
        }
    }

    private static void Run(GameRoom room, Action<GameRoom> action) => Run(room, r => { action(r); return 0; });

    // GameExceptions thrown here are mapped to HubExceptions by GameExceptionHubFilter.
    private static T Run<T>(GameRoom room, Func<GameRoom, T> action)
    {
        lock (room.Sync) return action(room);
    }

    private async Task LeaveCurrentRoomAsync(GameRoom? except = null)
    {
        var previous = rooms.ForConnection(Context.ConnectionId);
        if (previous is null || previous == except) return;
        rooms.Unbind(Context.ConnectionId);
        lock (previous.Sync) previous.Disconnect(Context.ConnectionId, Now);
        await notifier.BroadcastAsync(previous);
    }

    private async Task RecordCurrentQuestionAsync(GameRoom room)
    {
        long? questionId;
        IReadOnlyList<long> audience;
        lock (room.Sync)
        {
            questionId = room.Phase == GamePhase.Question ? room.CurrentQuestion?.QuestionId : null;
            audience = room.GameAudienceUserIds;
        }
        if (questionId is null) return;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<QuestionProvider>()
                .RecordSeenAsync(questionId.Value, audience, CancellationToken.None);
        }
        catch (Exception ex)
        {
            // History is best-effort: never break a running game because of it.
            logger.LogWarning(ex, "Could not record question history for room {Code}", room.Code);
        }
    }
}
