using System.CommandLine;
using System.CommandLine.Parsing;
using System.Text.Json;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SimWorld.Abstractions.Generated;
using WatsonWebserver;
using WatsonWebserver.Core;

namespace SimWorld.Api;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);
        var configuration = builder.Configuration;

        var hostOption = new Option<string>("--host") { Description = "The host to bind the SimWorld API to." };
        var portOption = new Option<int>("--port") { Description = "The port to bind the SimWorld API to." };

        var rootCommand = new RootCommand("SimWorld HTTP API (WatsonWebserver)")
        {
            hostOption,
            portOption
        };

        var parseResult = rootCommand.Parse(args);
        var host = parseResult.GetValue(hostOption);
        if (string.IsNullOrWhiteSpace(host)) host = configuration["SimWorld:ApiHost"] ?? "127.0.0.1";

        var port = parseResult.GetValue(portOption);
        if (port <= 0) port = configuration.GetValue("SimWorld:ApiPort", 5005);

        using var app = builder.Build();
        var loggerFactory = app.Services.GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger("SimWorld.Api");

        await RunServerAsync(host, port, logger).ConfigureAwait(false);
        return 0;
    }

    private static async Task RunServerAsync(string host, int port, ILogger logger)
    {
        var settings = new WebserverSettings(host, port);
        using var server = new Webserver(settings, DefaultRoute);

        server.Routes.PreAuthentication.Static.Add(WatsonWebserver.Core.HttpMethod.GET, "/diagnostics/world", DiagnosticsRoute);
        server.Routes.PreAuthentication.Static.Add(WatsonWebserver.Core.HttpMethod.GET, "/health", HealthRoute);
        server.Routes.PreAuthentication.Static.Add(WatsonWebserver.Core.HttpMethod.GET, "/worlds", ListWorldsRoute);
        server.Routes.PreAuthentication.Static.Add(WatsonWebserver.Core.HttpMethod.GET, "/worlds/current", GetCurrentWorldRoute);
        server.Routes.PreAuthentication.Static.Add(WatsonWebserver.Core.HttpMethod.GET, "/worlds/current/events", GetCurrentWorldEventsRoute);

        server.Start();
        logger.LogInformation("SimWorld.Api listening on http://{Host}:{Port}", host, port);
        await Task.Delay(-1).ConfigureAwait(false);
    }

    private static async Task DiagnosticsRoute(HttpContextBase ctx)
    {
        ctx.Response.StatusCode = 200;
        ctx.Response.Headers["Content-Type"] = "application/json";
        var dto = new WorldDiagnosticsDto
        {
            Status = "ok",
            Message = "SimWorld diagnostics placeholder",
            Timestamp = DateTimeOffset.UtcNow,
            World = new SimWorld.Abstractions.Generated.World
            {
                Id = "test-world",
                Description = "Placeholder world diagnostics from SimWorld.Api."
            }
        };
        await ctx.Response.Send(JsonSerializer.Serialize(dto)).ConfigureAwait(false);
    }

    private static async Task HealthRoute(HttpContextBase ctx)
    {
        ctx.Response.StatusCode = 200;
        ctx.Response.Headers["Content-Type"] = "application/json";
        var dto = new ServiceHealthDto { Status = "healthy", Service = "simworld-api", Timestamp = DateTimeOffset.UtcNow, Details = new Dictionary<string, object>() };
        await ctx.Response.Send(JsonSerializer.Serialize(dto)).ConfigureAwait(false);
    }

    private static async Task ListWorldsRoute(HttpContextBase ctx)
    {
        ctx.Response.StatusCode = 200;
        ctx.Response.Headers["Content-Type"] = "application/json";
        var world = new WorldListItem
        {
            Id = "test-world",
            Name = "Test World",
            Description = "Placeholder world entry from SimWorld.Api.",
            CurrentTick = 1000,
            EarliestTick = 0,
            LatestTick = 1000,
            RegionCount = 10,
            SpeciesCount = 5,
            CultureCount = 2,
            LanguageCount = 3,
            CreatedAt = DateTime.UtcNow.AddDays(-1)
        };
        var dto = new WorldListViewDto { Worlds = new[] { world } };
        await ctx.Response.Send(JsonSerializer.Serialize(dto)).ConfigureAwait(false);
    }

    private static async Task GetCurrentWorldRoute(HttpContextBase ctx)
    {
        ctx.Response.StatusCode = 200;
        ctx.Response.Headers["Content-Type"] = "application/json";
        var dto = new WorldSummaryDto
        {
            Id = "test-world",
            Name = "Test World",
            Description = "Placeholder world summary from SimWorld.Api.",
            CurrentTick = 1000,
            EarliestTick = 0,
            LatestTick = 1000,
            RegionCount = 10,
            SpeciesCount = 5,
            CultureCount = 2,
            LanguageCount = 3,
            CreatedAt = DateTime.UtcNow.AddDays(-1)
        };
        await ctx.Response.Send(JsonSerializer.Serialize(dto)).ConfigureAwait(false);
    }

    private static async Task GetCurrentWorldEventsRoute(HttpContextBase ctx)
    {
        ctx.Response.StatusCode = 200;
        ctx.Response.Headers["Content-Type"] = "application/json";
        var dto = new WorldEventsViewDto
        {
            WorldId = "test-world",
            Events = new[]
            {
                new Event { Id = "evt-0001", Tick = 995, Type = "world.initialized", Description = "World initialization event (placeholder)." },
                new Event { Id = "evt-0002", Tick = 1000, Type = "world.tick-advanced", Description = "World advanced to current tick (placeholder)." }
            }
        };
        await ctx.Response.Send(JsonSerializer.Serialize(dto)).ConfigureAwait(false);
    }

    private static async Task DefaultRoute(HttpContextBase ctx)
    {
        ctx.Response.StatusCode = 404;
        await ctx.Response.Send("SimWorld.Api: route not found").ConfigureAwait(false);
    }
}
