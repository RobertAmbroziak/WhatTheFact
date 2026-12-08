using Microsoft.AspNetCore.SignalR;

namespace WhatTheFact.Api.Game;

/// <summary>Sends each connection its own view of the room (players only see their own answer, etc.).</summary>
public sealed class GameNotifier(IHubContext<GameHub> hub, TimeProvider clock)
{
    public const string RoomStateEvent = "roomState";
    public const string BannedEvent = "banned";
    public const string RoomClosedEvent = "roomClosed";

    public Task BroadcastAsync(GameRoom room)
    {
        List<(IReadOnlyCollection<string> Connections, RoomSnapshot Snapshot)> messages;
        lock (room.Sync)
        {
            var now = clock.GetUtcNow();
            messages = [(room.HostConnections.ToList(), room.SnapshotFor(null, now))];
            messages.AddRange(room.Players
                .Where(p => p.IsConnected)
                .Select(p => ((IReadOnlyCollection<string>)p.ConnectionIds.ToList(), room.SnapshotFor(p, now))));
        }
        return Task.WhenAll(messages
            .Where(m => m.Connections.Count > 0)
            .Select(m => hub.Clients.Clients(m.Connections).SendAsync(RoomStateEvent, m.Snapshot)));
    }

    public Task NotifyBannedAsync(IReadOnlyList<string> connections)
        => connections.Count == 0 ? Task.CompletedTask : hub.Clients.Clients(connections).SendAsync(BannedEvent);
}
