using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using MessagePipe;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Window.Avalonia.ViewModels;
using SimWorld.Window.Avalonia.Views;
using SimWorld.Window.Avalonia.Services;
using SimWorld.Window.Avalonia.Services.KeyboardShortcuts;
using SimWorld.Window.Avalonia.Services.Settings;
using SimWorld.Window.Avalonia.Plugins;
using SimWorld.Climate.Services.Extensions;
using System;
using System.IO;
using System.Threading.Tasks;

namespace SimWorld.Window.Avalonia;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;
    private IConfiguration? _configuration;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);

        // Load configuration
        _configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
            .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Production"}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var services = new ServiceCollection();

            services.AddMessagePipe();

            // Add configuration to DI
            services.AddSingleton<IConfiguration>(_configuration!);

            var pluginHost = PluginEnvironment.PluginHost;
            if (pluginHost is not null)
            {
                services.AddPluginSystem(pluginHost.Registry);
                services.AddServicesServiceProxy();
            }

            // Configure world state reader based on settings
            // Options: "InMemory" (default), "ArangoDB"
            var provider = _configuration?.GetValue<string>("WorldStateReader:Provider") ?? "InMemory";

            switch (provider.ToLowerInvariant())
            {
                case "arangodb":
                    // RFC-014 Phase 2: Connect to ArangoDB for production data
                    services.AddArangoWorldStateReader(_configuration!);
                    break;

                case "inmemory":
                default:
                    // RFC-014 Phase 1: In-memory projected world state reader with sample data
                    services.AddInMemoryProjectedWorldStateReader(seedSampleData: true);
                    break;
            }

            // TODO: RFC-024 world creation pipeline wiring requires stub implementations
            // for the full dependency chain. Add back when stubs are complete:
            // services.AddWorldCreationStubs();
            // services.AddWorldCreationPipeline();

            // RFC-014 Phase 3: Add polish services (settings, themes, shortcuts)
            services.AddPhase3Services();

            services.AddTransient<WorldMapViewModel>();
            services.AddTransient<TimelineViewModel>();
            services.AddTransient<EntityInspectorViewModel>();
            services.AddTransient<EventListViewModel>();
            services.AddTransient<MainWindowViewModel>();

            _serviceProvider = services.BuildServiceProvider();

            // Load user settings synchronously using Task.Run to avoid deadlock
            var settingsService = _serviceProvider.GetRequiredService<ISettingsService>();
            Task.Run(async () => await settingsService.LoadAsync()).GetAwaiter().GetResult();

            // Apply saved theme
            var themeService = _serviceProvider.GetRequiredService<ThemeService>();
            themeService.ApplySavedTheme();

            // Register keyboard shortcuts
            var shortcutService = _serviceProvider.GetRequiredService<KeyboardShortcutService>();
            var commandPublisher = _serviceProvider.GetRequiredService<IPublisher<UiCommand>>();
            DefaultShortcuts.RegisterAll(shortcutService, themeService, settingsService, commandPublisher);

            // Seed sample data on startup (only for InMemory provider)
            if (provider.Equals("InMemory", StringComparison.OrdinalIgnoreCase))
            {
                var seeder = _serviceProvider.GetService<IDataSeeder>();
                if (seeder is not null)
                {
                    Task.Run(async () => await seeder.SeedAsync()).GetAwaiter().GetResult();
                }
            }

            var vm = _serviceProvider.GetRequiredService<MainWindowViewModel>();

            var mainWindow = new MainWindow
            {
                DataContext = vm
            };

            // Inject services for button handlers and panel visibility
            mainWindow.InjectServices(themeService, shortcutService, settingsService);

            // Wire up keyboard shortcut handling
            mainWindow.KeyDown += (_, e) => shortcutService.TryHandle(e);

            // Handle UI commands from keyboard shortcuts
            var commandSubscriber = _serviceProvider.GetRequiredService<ISubscriber<UiCommand>>();
            commandSubscriber.Subscribe(cmd =>
            {
                global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    switch (cmd.Command)
                    {
                        case "TogglePanel" when cmd.Parameter is not null:
                            mainWindow.TogglePanel(cmd.Parameter);
                            break;
                        case "ShowHelp":
                            var dialog = new Views.HelpDialog(shortcutService.GetAllShortcuts());
                            dialog.ShowDialog(mainWindow);
                            break;
                    }
                });
            });

            // Save settings on window closing
            mainWindow.Closing += async (_, _) =>
            {
                await settingsService.SaveAsync();
            };

            desktop.MainWindow = mainWindow;
        }

        base.OnFrameworkInitializationCompleted();
    }
}
