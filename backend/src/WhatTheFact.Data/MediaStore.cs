using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using WhatTheFact.Data.Entities;

namespace WhatTheFact.Data;

/// <summary>Pictures live in the database (<see cref="MediaAsset"/>); identical bytes are stored once.</summary>
public static class MediaStore
{
    /// <summary>URL under which the API serves a picture.</summary>
    public static string? UrlFor(Guid? id) => id is { } value ? $"/api/media/{value}" : null;

    public static string HashOf(byte[] data) => Convert.ToHexStringLower(SHA256.HashData(data));

    /// <summary>Returns the existing asset with the same bytes, or adds a new one (saved with the next SaveChanges).</summary>
    public static async Task<MediaAsset> GetOrAddAsync(AppDbContext db, byte[] data, string contentType, string? name,
        CancellationToken ct = default)
    {
        var hash = HashOf(data);
        var existing = db.MediaAssets.Local.FirstOrDefault(m => m.Sha256 == hash)
            ?? await db.MediaAssets.FirstOrDefaultAsync(m => m.Sha256 == hash, ct);
        if (existing is not null) return existing;
        var asset = new MediaAsset { ContentType = contentType, Data = data, Sha256 = hash, SizeBytes = data.Length, Name = name };
        db.MediaAssets.Add(asset);
        return asset;
    }
}
