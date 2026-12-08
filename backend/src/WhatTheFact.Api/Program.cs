using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.SignalR;
using WhatTheFact.Api.Auth;
using WhatTheFact.Api.Game;
using WhatTheFact.Data;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddWhatTheFactData(
    configuration.GetConnectionString(DatabaseConfiguration.ConnectionStringName),
    configuration["Database:Provider"]);

builder.Services.AddScoped<UserSessionService>();
builder.Services.AddAuthentication(SessionCookieAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, SessionCookieAuthenticationHandler>(SessionCookieAuthenticationHandler.SchemeName, _ => { });
builder.Services.AddAuthorization();

var frontendOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (frontendOrigins.Length > 0)
{
    builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(frontendOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
}

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("guest", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddSignalR(o => o.AddFilter<GameExceptionHubFilter>())
    .AddJsonProtocol(o => o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddSingleton<RoomRegistry>();
builder.Services.AddSingleton<GameNotifier>();
builder.Services.AddScoped<QuestionProvider>();
builder.Services.AddScoped<GameHistoryService>();
builder.Services.AddHostedService<GameTicker>();

builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    // Behind a reverse proxy in Docker: trust X-Forwarded-* so cookies get Secure on https.
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

var app = builder.Build();

if (configuration.GetValue("Database:MigrateOnStartup", true))
    await app.Services.MigrateAsync();

app.UseForwardedHeaders();
app.UseExceptionHandler();
// The built React app (frontend/dist) is copied to wwwroot in the Docker image.
app.UseDefaultFiles();
app.UseStaticFiles();
if (frontendOrigins.Length > 0)
    app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapControllers();
app.MapHub<GameHub>("/hubs/game");
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;
