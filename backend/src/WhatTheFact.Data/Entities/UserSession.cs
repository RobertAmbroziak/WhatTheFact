namespace WhatTheFact.Data.Entities;

/// <summary>
/// A browser/device pairing. The raw token lives only in the httpOnly cookie;
/// the database stores its SHA-256 hash.
/// </summary>
public sealed class UserSession : BaseEntity
{
    public long UserId { get; set; }
    public User User { get; set; } = null!;
    public string TokenHash { get; set; } = string.Empty;
    public DateTimeOffset LastUsedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? RevokedAtUtc { get; set; }
}
