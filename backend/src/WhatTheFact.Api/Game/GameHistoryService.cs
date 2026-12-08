using Microsoft.EntityFrameworkCore;
using WhatTheFact.Data;
using WhatTheFact.Data.Entities;

namespace WhatTheFact.Api.Game;

/// <param name="PlacementPercent">Ranking points won ÷ ranking points possible, in %; null until a game with 2+ players.</param>
public sealed record PlayerStatsDto(int GamesPlayed, int Wins, int TotalScore, int PlacementPoints, int? PlacementPercent);

/// <summary>One finished game from the player's point of view.</summary>
public sealed record GameHistoryItemDto(
    Guid GameId, string Title, DateTimeOffset FinishedAtUtc, int PlayerCount, int Rank, int Score, int QuestionsPlayed, bool IsWinner);

/// <summary>Stores finished games and computes per-user statistics from them.</summary>
public sealed class GameHistoryService(AppDbContext db)
{
    /// <summary>
    /// Inserts or updates the game (keyed by <see cref="GameResult.GameId"/>): the admin may still
    /// edit scores on the results screen, and every edit rewrites the standings.
    /// </summary>
    public async Task SaveAsync(GameResult result, CancellationToken ct)
    {
        var game = await db.PlayedGames.Include(g => g.Players).FirstOrDefaultAsync(g => g.PublicId == result.GameId, ct);
        if (game is null)
        {
            game = new PlayedGame { PublicId = result.GameId };
            db.PlayedGames.Add(game);
        }
        game.RoomCode = result.RoomCode;
        game.Title = Truncate(result.Title ?? string.Empty, 200);
        game.StartedAtUtc = result.StartedAtUtc;
        game.FinishedAtUtc = result.FinishedAtUtc;
        game.QuestionCount = result.QuestionCount;
        game.QuestionsPlayed = result.QuestionsPlayed;
        game.PlayerCount = result.Players.Count;

        db.PlayedGamePlayers.RemoveRange(game.Players);
        game.Players.Clear();
        foreach (var p in result.Players)
            game.Players.Add(new PlayedGamePlayer
            {
                UserId = p.UserId, DisplayName = Truncate(p.Name, 40), Score = p.Score, Rank = p.Rank,
                PlacementPoints = p.PlacementPoints, MaxPlacementPoints = p.MaxPlacementPoints, IsWinner = p.IsWinner,
            });
        await db.SaveChangesAsync(ct);
    }

    public async Task<PlayerStatsDto> GetStatsAsync(long userId, CancellationToken ct)
    {
        var s = await db.PlayedGamePlayers.AsNoTracking()
            .Where(p => p.UserId == userId)
            .GroupBy(p => p.UserId)
            .Select(g => new
            {
                Games = g.Count(),
                Wins = g.Count(p => p.IsWinner),
                Score = g.Sum(p => p.Score),
                Points = g.Sum(p => p.PlacementPoints),
                MaxPoints = g.Sum(p => p.MaxPlacementPoints),
            })
            .FirstOrDefaultAsync(ct);
        if (s is null) return new PlayerStatsDto(0, 0, 0, 0, null);
        int? percent = s.MaxPoints > 0 ? (int)Math.Round(100.0 * s.Points / s.MaxPoints) : null;
        return new PlayerStatsDto(s.Games, s.Wins, s.Score, s.Points, percent);
    }

    public async Task<IReadOnlyList<GameHistoryItemDto>> GetRecentGamesAsync(long userId, int take, CancellationToken ct)
        => await db.PlayedGamePlayers.AsNoTracking()
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.PlayedGame.FinishedAtUtc)
            .Take(Math.Clamp(take, 1, 100))
            .Select(p => new GameHistoryItemDto(p.PlayedGame.PublicId, p.PlayedGame.Title, p.PlayedGame.FinishedAtUtc,
                p.PlayedGame.PlayerCount, p.Rank, p.Score, p.PlayedGame.QuestionsPlayed, p.IsWinner))
            .ToListAsync(ct);

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
