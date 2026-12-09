using WhatTheFact.Data.Entities;

namespace WhatTheFact.Api.Game;

public sealed record RoomSnapshot(
    string Code,
    GamePhase Phase,
    DateTimeOffset ServerTimeUtc,
    GameSettings Settings,
    string? SelectionTitle,
    IReadOnlyList<PlayerDto> Players,
    QuestionDto? Question,
    ViewerDto Viewer,
    bool IsPaused,
    int? LastRevealedQuestionIndex,
    int AnsweredCount,
    int ActivePlayerCount,
    IReadOnlyList<BannedDto> Banned);

/// <summary>A banned player, visible to the admin only.</summary>
public sealed record BannedDto(Guid Id, string Name);

/// <summary>
/// <see cref="Score"/> and <see cref="LastAnswerCorrect"/> are null for other players (and for everyone on the TV)
/// while the game runs with the ranking hidden.
/// </summary>
public sealed record PlayerDto(
    Guid Id, string Name, int? Score, bool IsAdmin, bool IsConnected, bool IsSpectator,
    bool HasAnswered, bool? LastAnswerCorrect, bool? LastQuestionPoint);

public sealed record QuestionDto(
    int Index, int Total, string? Text, string? ImageUrl, IReadOnlyList<AnswerDto> Answers,
    DateTimeOffset? EndsAtUtc, int RemainingMs, int TimeLimitSeconds,
    Guid? CorrectAnswerId, IReadOnlyDictionary<Guid, int>? AnswerCounts, QuestionType Type,
    int Level, string? ImageCredit);

public sealed record AnswerDto(Guid Id, string? Text, string? ImageUrl);

public enum ViewerRole { Host, Player }

public sealed record ViewerDto(ViewerRole Role, Guid? PlayerId, bool IsAdmin, bool IsSpectator, Guid? AnswerId);
