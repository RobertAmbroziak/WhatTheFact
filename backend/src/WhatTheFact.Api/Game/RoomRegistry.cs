using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace WhatTheFact.Api.Game;

/// <summary>All live rooms (in memory) and which room each SignalR connection belongs to.</summary>
public sealed class RoomRegistry(TimeProvider clock)
{
    // No 0/O, 1/I/L: codes are read off a TV screen.
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    private const int CodeLength = 5;

    private readonly ConcurrentDictionary<string, GameRoom> _rooms = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> _connectionRooms = new();

    public GameRoom Create(string? language = null)
    {
        while (true)
        {
            var code = new string(Enumerable.Range(0, CodeLength)
                .Select(_ => Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)]).ToArray());
            var room = new GameRoom(code, clock.GetUtcNow(), language);
            if (_rooms.TryAdd(code, room)) return room;
        }
    }

    public GameRoom? Find(string? code)
        => code is not null && _rooms.TryGetValue(code.Trim(), out var room) ? room : null;

    public GameRoom Get(string? code) => Find(code) ?? throw new GameException(GameErrors.RoomNotFound);

    public IReadOnlyCollection<GameRoom> All => [.. _rooms.Values];

    public void Bind(string connectionId, string code) => _connectionRooms[connectionId] = code;

    public GameRoom? Unbind(string connectionId)
        => _connectionRooms.TryRemove(connectionId, out var code) ? Find(code) : null;

    public GameRoom? ForConnection(string connectionId)
        => _connectionRooms.TryGetValue(connectionId, out var code) ? Find(code) : null;

    public void Remove(GameRoom room) => _rooms.TryRemove(room.Code, out _);
}
