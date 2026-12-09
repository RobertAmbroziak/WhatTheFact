namespace WhatTheFact.Api.Game;

/// <summary>Drives timers (question deadlines, admin hand-over) and removes abandoned rooms.</summary>
public sealed class GameTicker(RoomRegistry rooms, GameNotifier notifier, TimeProvider clock, IServiceScopeFactory scopes, ILogger<GameTicker> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan AbandonedAfter = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan MaxIdle = TimeSpan.FromHours(6);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var now = clock.GetUtcNow();
            foreach (var room in rooms.All)
            {
                try
                {
                    bool changed, remove;
                    long? questionId = null;
                    IReadOnlyList<long> audience = [];
                    GameResult? result = null;
                    lock (room.Sync)
                    {
                        var oldIndex = room.CurrentIndex;
                        changed = room.Tick(now);
                        if (room.Phase == GamePhase.Question && room.CurrentIndex != oldIndex)
                        {
                            questionId = room.CurrentQuestion?.QuestionId;
                            audience = room.GameAudienceUserIds;
                        }
                        result = room.FinalResult();
                        var idle = now - room.LastActivityUtc;
                        remove = (!room.HasConnections && idle > AbandonedAfter) || idle > MaxIdle;
                    }
                    if (remove) rooms.Remove(room);
                    else if (changed)
                    {
                        if (questionId is { } id)
                        {
                            try
                            {
                                await using var scope = scopes.CreateAsyncScope();
                                await scope.ServiceProvider.GetRequiredService<QuestionProvider>().RecordSeenAsync(id, audience, stoppingToken);
                            }
                            catch (Exception ex) { logger.LogWarning(ex, "Could not record question history for room {Code}", room.Code); }
                        }
                        if (result is not null)
                        {
                            try
                            {
                                await using var scope = scopes.CreateAsyncScope();
                                await scope.ServiceProvider.GetRequiredService<GameHistoryService>().SaveAsync(result, stoppingToken);
                            }
                            catch (Exception ex) { logger.LogWarning(ex, "Could not save game {GameId} of room {Code}", result.GameId, room.Code); }
                        }
                        await notifier.BroadcastAsync(room);
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Tick failed for room {Code}", room.Code);
                }
            }
        }
    }
}
