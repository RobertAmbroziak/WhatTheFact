using System.Text;

namespace WhatTheFact.Api.Auth;

public static class DisplayNames
{
    public const int MaxLength = 24;

    /// <summary>Trims, collapses whitespace, strips control characters. Null when nothing usable remains.</summary>
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var builder = new StringBuilder(value.Length);
        var lastWasSpace = false;
        foreach (var ch in value.Trim())
        {
            if (char.IsControl(ch)) continue;
            var space = char.IsWhiteSpace(ch);
            if (space && lastWasSpace) continue;
            builder.Append(space ? ' ' : ch);
            lastWasSpace = space;
        }
        var result = builder.ToString().Trim();
        if (result.Length == 0) return null;
        return result.Length > MaxLength ? result[..MaxLength].TrimEnd() : result;
    }
}
