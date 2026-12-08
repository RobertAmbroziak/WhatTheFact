namespace WhatTheFact.Api.Game;

/// <summary>Drives timers (question deadlines, admin hand-over) and removes abandoned rooms.</summary>
public sealed class GameTicker(RoomRegistry rooms, GameNotifier notifier, TimeProvider clock, ILogger<GameTicker> logger)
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
                    lock (room.Sync)
                    {
                        changed = room.Tick(now);
                        var idle = now - room.LastActivityUtc;
                        remove = (!room.HasConnections && idle > AbandonedAfter) || idle > MaxIdle;
                    }
                    if (remove) rooms.Remove(room);
                    else if (changed) await notifier.BroadcastAsync(room);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Tick failed for room {Code}", room.Code);
                }
            }
        }
    }
}
