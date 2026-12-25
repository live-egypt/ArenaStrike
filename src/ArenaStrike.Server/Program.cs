using ArenaStrike.Core;
using ArenaStrike.Server;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = WebApplication.CreateBuilder(args);

// Logs go to stdout (container / systemd journal). No file logging, no secrets in logs.
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

builder.Services.AddHealthChecks();
builder.Services.AddSingleton<ConnectionManager>();
builder.Services.AddSingleton<GameHost>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<GameHost>());

// Single port, plain HTTP behind a TLS-terminating reverse proxy in production.
// The server never terminates TLS itself: see docs/RUNBOOK.md.
// Kestrel listens on 8080 (non-privileged, matches the Docker image).
builder.WebHost.UseUrls("http://+:8080");

var app = builder.Build();

app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(30),
});

// Liveness: the process is up. Readiness is the same for v1 (in-memory, no deps).
// Orchestrators probe this from outside the container (chiseled image has no shell/curl).
app.MapHealthChecks("/health");

app.MapGet("/api/info", (GameHost host) =>
{
    return Results.Json(new
    {
        version = 1,
        protocol = GameConfig.ProtocolVersion,
        tick = host.CurrentTick,
        players = host.PlayerCount,
        humans = host.HumanPlayerCount,
        uptimeSeconds = host.UptimeSeconds,
    });
});

app.Map("/ws", async (HttpContext context, ConnectionManager connections, GameHost host) =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }
    using var ws = await context.WebSockets.AcceptWebSocketAsync();
    await connections.HandleConnectionAsync(ws, host, context.RequestAborted);
});

app.Run();
