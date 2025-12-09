using Avalonia;
using Avalonia.ReactiveUI;
using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PluginArchi.Extensibility.Hosting;
using SimWorld.Console.Command;
using SimWorld.Window.Avalonia.Services;
using SimWorld.Window.Avalonia.Plugins;

namespace SimWorld.Window.Avalonia;

class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        if (args is { Length: > 0 } && Array.Exists(args, a => string.Equals(a, "--cli", StringComparison.OrdinalIgnoreCase)))
        {
            RunCli(args);
            return;
        }

        var baseDir = AppContext.BaseDirectory;
        var pluginsDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(baseDir, "..", "..", "plugins"));

        var pluginHostBuilder = new PluginHostBuilder()
            .AddAssemblies(typeof(Program).Assembly);

        if (System.IO.Directory.Exists(pluginsDir))
        {
            pluginHostBuilder.AddPluginDirectory(pluginsDir, System.IO.SearchOption.AllDirectories);
        }

        var pluginHost = pluginHostBuilder.Build();
        PluginEnvironment.PluginHost = pluginHost;

        try
        {
            pluginHost.InitializeAsync().GetAwaiter().GetResult();

            BuildAvaloniaApp()
                .StartWithClassicDesktopLifetime(args);
        }
        finally
        {
            pluginHost.DisposeAsync().GetAwaiter().GetResult();
            PluginEnvironment.PluginHost = null;
        }
    }

    private static void RunCli(string[] args)
    {
        // Forward all arguments except the --cli flag to the shared SimWorld CLI library
        var forwardedArgs = args
            .Where(a => !string.Equals(a, "--cli", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        // Use generic host to provide configuration and logging for CLI execution
        var builder = Microsoft.Extensions.Hosting.Host.CreateApplicationBuilder(forwardedArgs);

        using var host = builder.Build();
        var loggerFactory = host.Services.GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger("SimWorld.Console");

        logger.LogInformation("Starting SimWorld console commands with args: {Args}", forwardedArgs);

        SimWorldCli.Run(forwardedArgs);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .UseReactiveUI()
            .WithInterFont()
            .LogToTrace();
}
