using System.Net;
using System.Net.NetworkInformation;
using ArenaStrike.Core;
using ArenaStrike.Server;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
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

// X-Forwarded-* is honored only from explicitly configured proxies/networks.
// Unconfigured values keep ASP.NET's default (loopback only); production
// deployments must list their real proxy in appsettings.Production.json.
// Anything forwarded by an unknown peer is ignored, not trusted.
var forwardedOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
foreach (string entry in ForwardedHeadersConfig.ReadEntries(builder.Configuration, "ForwardedHeaders:KnownProxies"))
{
    if (!IPAddress.TryParse(entry, out IPAddress? proxyIp))
    {
        throw new InvalidOperationException($"Invalid ForwardedHeaders:KnownProxies entry: '{entry}'.");
    }
    forwardedOptions.KnownProxies.Add(proxyIp);
}
foreach (string entry in ForwardedHeadersConfig.ReadEntries(builder.Configuration, "ForwardedHeaders:KnownNetworks"))
{
    if (!System.Net.IPNetwork.TryParse(entry, out System.Net.IPNetwork proxyNetwork))
    {
        throw new InvalidOperationException($"Invalid ForwardedHeaders:KnownNetworks CIDR: '{entry}'.");
    }
    forwardedOptions.KnownIPNetworks.Add(proxyNetwork);
}
app.UseForwardedHeaders(forwardedOptions);

var allowedOrigins = builder.Configuration["WebSocket:AllowedOrigins"];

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
    // Cross-site WebSocket hijacking guard. Browsers always send Origin;
    // native clients do not, so a missing header is allowed.
    string? origin = context.Request.Headers.ContainsKey("Origin")
        ? context.Request.Headers.Origin.ToString()
        : null;
    if (!IngressPolicy.IsOriginAllowed(origin, allowedOrigins))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }
    using var ws = await context.WebSockets.AcceptWebSocketAsync();
    await connections.HandleConnectionAsync(ws, host, context.RequestAborted);
});

app.Run();
