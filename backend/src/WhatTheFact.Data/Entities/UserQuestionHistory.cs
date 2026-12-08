namespace WhatTheFact.Data.Entities;

/// <summary>Which questions a user has already been shown, so random games can avoid repeats.</summary>
public sealed class UserQuestionHistory
{
    public long UserId { get; set; }
    public long QuestionId { get; set; }
    public Question Question { get; set; } = null!;
    public int TimesSeen { get; set; }
    public DateTimeOffset FirstSeenAtUtc { get; set; }
    public DateTimeOffset LastSeenAtUtc { get; set; }
}
