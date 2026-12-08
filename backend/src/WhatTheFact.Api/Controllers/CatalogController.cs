using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WhatTheFact.Data;
using WhatTheFact.Data.Entities;

namespace WhatTheFact.Api.Controllers;

/// <param name="LevelCounts">Questions per level: index 0 = level 1 … index 4 = level 5.</param>
public sealed record CatalogTag(Guid Id, string Name, int[] LevelCounts);

/// <param name="LevelCounts">Questions per level in the whole category (index 0 = level 1).</param>
public sealed record CatalogCategory(Guid Id, string Name, string? Description, int[] LevelCounts, IReadOnlyList<CatalogTag> Tags);

[ApiController]
[Route("api")]
[Authorize]
public sealed class CatalogController(AppDbContext db) : ControllerBase
{
    /// <summary>
    /// Categories with their tags and question counts per level, for the admin's game settings.
    /// Category names come in <paramref name="lang"/> (the room language; Polish when missing).
    /// </summary>
    [HttpGet("catalog")]
    public async Task<IReadOnlyList<CatalogCategory>> Catalog([FromQuery] string? lang, CancellationToken ct)
    {
        var categories = await db.Categories.AsNoTracking()
            .OrderBy(c => c.SortOrder)
            .Select(c => new { c.Id, c.PublicId, c.Translations })
            .ToListAsync(ct);
        var tags = await db.Tags.AsNoTracking()
            .OrderBy(t => t.SortOrder).ThenBy(t => t.Name)
            .Select(t => new { t.Id, t.PublicId, t.CategoryId, t.Name })
            .ToListAsync(ct);
        var counts = await db.Questions.AsNoTracking()
            .GroupBy(q => new { q.TagId, q.Level })
            .Select(g => new { g.Key.TagId, g.Key.Level, Count = g.Count() })
            .ToListAsync(ct);

        int[] LevelCounts(IEnumerable<long> tagIds)
        {
            var set = tagIds.ToHashSet();
            var result = new int[Question.MaxLevel];
            foreach (var c in counts.Where(c => set.Contains(c.TagId) && c.Level is >= Question.MinLevel and <= Question.MaxLevel))
                result[c.Level - 1] += c.Count;
            return result;
        }

        return [.. categories.Select(c =>
        {
            var text = Category.Pick(c.Translations, lang);
            var own = tags.Where(t => t.CategoryId == c.Id).ToList();
            return new CatalogCategory(c.PublicId, text?.Name ?? "?", text?.Description, LevelCounts(own.Select(t => t.Id)),
                [.. own.Select(t => new CatalogTag(t.PublicId, t.Name, LevelCounts([t.Id])))]);
        })];
    }
}
