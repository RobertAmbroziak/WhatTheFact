namespace WhatTheFact.Data.Entities;

/// <summary>
/// A picture stored in the database (not on disk), served by <c>GET /api/media/{Id}</c>.
/// The id is the public, unguessable URL part, so questions point at it without a join.
/// The same bytes are stored once (unique <see cref="Sha256"/>). Pictures are about 800×800 px.
/// </summary>
public sealed class MediaAsset
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>For example image/jpeg or image/webp.</summary>
    public string ContentType { get; set; } = string.Empty;
    public byte[] Data { get; set; } = [];
    /// <summary>Lowercase hex SHA-256 of <see cref="Data"/>; also the HTTP ETag.</summary>
    public string Sha256 { get; set; } = string.Empty;
    public int SizeBytes { get; set; }
    /// <summary>Optional label, e.g. the original file name.</summary>
    public string? Name { get; set; }
    /// <summary>Where the picture comes from (e.g. its Wikimedia Commons page).</summary>
    public string? SourceUrl { get; set; }
    /// <summary>For example "CC BY-SA 4.0" or "Public domain".</summary>
    public string? License { get; set; }
    /// <summary>Author to credit, as the license requires.</summary>
    public string? Author { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }

    /// <summary>"Author · License", or null when neither is known.</summary>
    public static string? Credit(string? author, string? license)
    {
        var parts = new[] { author, license }.Where(p => !string.IsNullOrWhiteSpace(p)).ToArray();
        return parts.Length == 0 ? null : string.Join(" · ", parts);
    }
}
