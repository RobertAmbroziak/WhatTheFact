using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WhatTheFact.Api.Auth;
using WhatTheFact.Api.Game;

namespace WhatTheFact.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/me")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MeController(GameHistoryService history) : ControllerBase
{
    /// <summary>Games played, wins, total points and average placement of the current user.</summary>
    [HttpGet("stats")]
    public Task<PlayerStatsDto> Stats(CancellationToken ct) => history.GetStatsAsync(User.GetUserId(), ct);

    /// <summary>The user's latest finished games, newest first.</summary>
    [HttpGet("games")]
    public Task<IReadOnlyList<GameHistoryItemDto>> Games([FromQuery] int take = 20, CancellationToken ct = default)
        => history.GetRecentGamesAsync(User.GetUserId(), take, ct);
}
