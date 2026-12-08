using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using WhatTheFact.Data;

namespace WhatTheFact.Api.Controllers;

/// <summary>
/// Serves pictures stored in the database. A picture never changes under its id,
/// so browsers (TV and phones) download it once and then use their cache.
/// </summary>
[ApiController]
[Route("api/media")]
[AllowAnonymous] // ids are random GUIDs; <img> on the TV must load without extra headers
public sealed class MediaController(AppDbContext db) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var meta = await db.MediaAssets.AsNoTracking()
            .Where(m => m.Id == id)
            .Select(m => new { m.Sha256, m.ContentType })
            .FirstOrDefaultAsync(ct);
        if (meta is null) return NotFound();

        var etag = new EntityTagHeaderValue($"\"{meta.Sha256}\"");
        Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        Response.Headers.ETag = etag.ToString();
        if (Request.GetTypedHeaders().IfNoneMatch.Any(t => t.Compare(etag, useStrongComparison: false)))
            return StatusCode(StatusCodes.Status304NotModified);

        var data = await db.MediaAssets.AsNoTracking().Where(m => m.Id == id).Select(m => m.Data).FirstAsync(ct);
        return File(data, meta.ContentType);
    }
}
