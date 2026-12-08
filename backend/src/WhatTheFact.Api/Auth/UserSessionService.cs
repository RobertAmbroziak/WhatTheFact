using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using WhatTheFact.Data;
using WhatTheFact.Data.Entities;

namespace WhatTheFact.Api.Auth;

public sealed record CurrentUserDto(Guid Id, string DisplayName, bool IsGuest);

/// <summary>
/// Device sessions: a random 256-bit token in an httpOnly cookie, its SHA-256 hash in the database.
/// A guest account is created on first visit and remembered by the browser for a year.
/// </summary>
public sealed class UserSessionService(AppDbContext db, TimeProvider clock)
{
    public const string CookieName = "wtf_session";
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(365);
    private static readonly TimeSpan TouchEvery = TimeSpan.FromHours(1);

    public async Task<User?> ValidateAsync(string? token, CancellationToken ct)
    {
        if (!IsToken(token)) return null;
        var hash = Hash(token!);
        var now = clock.GetUtcNow();
        var session = await db.UserSessions.Include(s => s.User)
            .FirstOrDefaultAsync(s => s.TokenHash == hash, ct);
        if (session is null || session.RevokedAtUtc is not null || session.ExpiresAtUtc <= now) return null;
        if (now - session.LastUsedAtUtc > TouchEvery)
        {
            session.LastUsedAtUtc = now;
            session.User.LastSeenAtUtc = now;
            await db.SaveChangesAsync(ct);
        }
        return session.User;
    }

    public async Task<(string Token, User User, DateTimeOffset ExpiresAtUtc)> CreateGuestAsync(string? displayName, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var user = new User { DisplayName = DisplayNames.Normalize(displayName) ?? "Gość", IsGuest = true, LastSeenAtUtc = now };
        var session = new UserSession { User = user, TokenHash = Hash(token), LastUsedAtUtc = now, ExpiresAtUtc = now + Lifetime };
        db.UserSessions.Add(session);
        await db.SaveChangesAsync(ct);
        return (token, user, session.ExpiresAtUtc);
    }

    public async Task<User?> RenameAsync(long userId, string displayName, CancellationToken ct)
    {
        var name = DisplayNames.Normalize(displayName);
        if (name is null) return null;
        var user = await db.Users.FirstAsync(u => u.Id == userId, ct);
        user.DisplayName = name;
        await db.SaveChangesAsync(ct);
        return user;
    }

    public async Task RevokeAsync(string? token, CancellationToken ct)
    {
        if (!IsToken(token)) return;
        var hash = Hash(token!);
        var session = await db.UserSessions.FirstOrDefaultAsync(s => s.TokenHash == hash, ct);
        if (session is null || session.RevokedAtUtc is not null) return;
        session.RevokedAtUtc = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
    }

    public static CurrentUserDto ToDto(User user) => new(user.PublicId, user.DisplayName, user.IsGuest);

    private static bool IsToken(string? token) => token is { Length: 64 } && token.All(Uri.IsHexDigit);

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
