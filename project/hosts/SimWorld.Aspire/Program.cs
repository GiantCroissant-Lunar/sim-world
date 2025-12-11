using System;
using System.Diagnostics;
using System.IO;
using Aspire.Hosting;
using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

var configuration = builder.Configuration;

// Resolve the Sim-World repository root (this repo)
var simWorldRepoRoot = GetGitRepositoryRoot()
    ?? GetRepoRootByTraversal();

if (!File.Exists(Path.Combine(simWorldRepoRoot, "Taskfile.yml")) && !File.Exists(Path.Combine(simWorldRepoRoot, "README.md")))
{
    throw new InvalidOperationException(
        $"Sim-World repository root not found. Expected marker files at '{simWorldRepoRoot}'. " +
        $"AppContext.BaseDirectory was '{AppContext.BaseDirectory}'.");
}

var apiHost = configuration["SimWorld:ApiHost"] ?? "127.0.0.1";
var apiPort = configuration.GetValue("SimWorld:ApiPort", 5005);

// SimWorld HTTP API (WatsonWebserver-based)
var api = builder.AddExecutable(
    "simworld-api",
    "dotnet",
    simWorldRepoRoot,
    "run",
    "--project", "project/hosts/SimWorld.Api",
    "--",
    "--host", apiHost,
    "--port", apiPort.ToString()
);

// SimWorld desktop UI host
var ui = builder.AddExecutable(
    "simworld-ui",
    "dotnet",
    simWorldRepoRoot,
    "run",
    "--project", "project/hosts/SimWorld.Host.Avalonia"
);

// SimWorld command-line host (uses Avalonia host in CLI mode)
var cli = builder.AddExecutable(
    "simworld-cli",
    "dotnet",
    simWorldRepoRoot,
    "run",
    "--project", "project/hosts/SimWorld.Host.Avalonia",
    "--",
    "--cli"
);

// SimWorld MCP server (JSON-RPC over stdio) that talks to SimWorld.Api via HTTP.
var mcp = builder.AddExecutable(
    "simworld-mcp",
    "dotnet",
    simWorldRepoRoot,
    "run",
    "--project", "project/hosts/SimWorld.McpServer"
);

mcp
    .WaitFor(api)
    .WithEnvironment(env =>
    {
        env.EnvironmentVariables["SIMWORLD_API_HOST"] = $"http://{apiHost}:{apiPort}";
    });

builder.Build().Run();

static string? GetGitRepositoryRoot()
{
    try
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "git",
            Arguments = "rev-parse --show-toplevel",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = AppContext.BaseDirectory
        };

        using var process = Process.Start(startInfo);
        if (process == null) return null;

        var output = process.StandardOutput.ReadToEnd().Trim();
        process.WaitForExit();

        if (process.ExitCode == 0 && !string.IsNullOrEmpty(output))
        {
            return Path.GetFullPath(output);
        }
    }
    catch
    {
    }

    return null;
}

static string GetRepoRootByTraversal()
{
    // From bin/{Config}/{TFM} we traverse up 6 levels to reach {repoRoot}:
    //   Level 1: {TFM}     → bin/{Config}
    //   Level 2: {Config}  → bin
    //   Level 3: bin       → SimWorld.Aspire
    //   Level 4: SimWorld.Aspire → hosts
    //   Level 5: hosts     → project
    //   Level 6: project   → {repoRoot} (sim-world)
    return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".."));
}
