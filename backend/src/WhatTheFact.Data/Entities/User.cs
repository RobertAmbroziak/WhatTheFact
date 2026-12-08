namespace WhatTheFact.Data.Entities;

public sealed class User : PublicEntity
{
    public string DisplayName { get; set; } = string.Empty;
    /// <summary>True for an anonymous cookie account. Permanent accounts (email, Google, Facebook) come later.</summary>
    public bool IsGuest { get; set; } = true;
    public DateTimeOffset? LastSeenAtUtc { get; set; }

    public List<UserSession> Sessions { get; set; } = [];
}
