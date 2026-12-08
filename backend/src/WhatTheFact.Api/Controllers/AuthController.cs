using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WhatTheFact.Api.Auth;

namespace WhatTheFact.Api.Controllers;

public sealed record GuestRequest(string? DisplayName);
public sealed record RenameRequest(string DisplayName);

[ApiController]
[Route("api/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(UserSessionService sessions) : ControllerBase
{
    /// <summary>Returns the remembered user for this browser, creating a guest on first visit.</summary>
    [AllowAnonymous]
    [HttpPost("guest")]
    [EnableRateLimiting("guest")]
    public async Task<ActionResult<CurrentUserDto>> Guest(GuestRequest? request, CancellationToken ct)
    {
        var existing = await sessions.ValidateAsync(Request.Cookies[UserSessionService.CookieName], ct);
        if (existing is not null) return UserSessionService.ToDto(existing);
        var (token, user, expires) = await sessions.CreateGuestAsync(request?.DisplayName, ct);
        Response.Cookies.Append(UserSessionService.CookieName, token, new CookieOptions
        {
            HttpOnly = true,
            // Phones on the LAN reach a dev server over plain http, so Secure follows the request.
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = expires,
            IsEssential = true,
        });
        return UserSessionService.ToDto(user);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<CurrentUserDto>> Me(CancellationToken ct)
    {
        var user = await sessions.ValidateAsync(Request.Cookies[UserSessionService.CookieName], ct);
        return user is null ? Unauthorized() : UserSessionService.ToDto(user);
    }

    [Authorize]
    [HttpPut("me")]
    public async Task<ActionResult<CurrentUserDto>> Rename(RenameRequest request, CancellationToken ct)
    {
        var user = await sessions.RenameAsync(User.GetUserId(), request.DisplayName, ct);
        return user is null ? ValidationProblem("errors.invalidName") : UserSessionService.ToDto(user);
    }

    /// <summary>Forgets this device: revokes the session and deletes the cookie.</summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await sessions.RevokeAsync(Request.Cookies[UserSessionService.CookieName], ct);
        Response.Cookies.Delete(UserSessionService.CookieName, new CookieOptions { Path = "/" });
        return NoContent();
    }
}
