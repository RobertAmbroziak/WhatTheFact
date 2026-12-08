namespace WhatTheFact.Data.Entities;

/// <summary>A finished game, written when the room reaches the final results.</summary>
public sealed class PlayedGame : PublicEntity
{
    public string RoomCode { get; set; } = string.Empty;
    /// <summary>What was played (category and tag names) at the time of the game.</summary>
    public string Title { get; set; } = string.Empty;
    public DateTimeOffset StartedAtUtc { get; set; }
    public DateTimeOffset FinishedAtUtc { get; set; }
    public int QuestionCount { get; set; }
    /// <summary>Questions actually played; lower than <see cref="QuestionCount"/> when the admin ended early.</summary>
    public int QuestionsPlayed { get; set; }
    /// <summary>Players who could answer (spectators excluded).</summary>
    public int PlayerCount { get; set; }

    public List<PlayedGamePlayer> Players { get; set; } = [];
}

/// <summary>One player's result in a <see cref="PlayedGame"/>.</summary>
public sealed class PlayedGamePlayer : BaseEntity
{
    public long PlayedGameId { get; set; }
    public PlayedGame PlayedGame { get; set; } = null!;
    public long UserId { get; set; }
    public User User { get; set; } = null!;
    /// <summary>Name used in this game.</summary>
    public string DisplayName { get; set; } = string.Empty;
    /// <summary>Points scored in the game (1 per correct answer, after any admin edits).</summary>
    public int Score { get; set; }
    /// <summary>1-based; equal scores share a place (1, 2, 2, 4).</summary>
    public int Rank { get; set; }
    /// <summary>Ranking points: players − rank, so with 4 players the places give 3, 2, 1, 0.</summary>
    public int PlacementPoints { get; set; }
    /// <summary>The most ranking points this game could give (players − 1).</summary>
    public int MaxPlacementPoints { get; set; }
    public bool IsWinner { get; set; }
}
