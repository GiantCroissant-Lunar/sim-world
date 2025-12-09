using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using MessagePipe;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Window.Avalonia.ViewModels;
using SimWorld.Window.Avalonia.Views;
using SimWorld.Window.Avalonia.Services;
using SimWorld.Window.Avalonia.Plugins;
using SimWorld.Climate.Services.Extensions;

namespace SimWorld.Window.Avalonia;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var services = new ServiceCollection();

            services.AddMessagePipe();

            var pluginHost = PluginEnvironment.PluginHost;
            if (pluginHost is not null)
            {
                services.AddPluginSystem(pluginHost.Registry);
                services.AddServicesServiceProxy();
            }

            // Use in-memory projected world state reader with sample data
            // This connects the UI to real projector logic without requiring a database
            services.AddInMemoryProjectedWorldStateReader(seedSampleData: true);

            services.AddTransient<WorldMapViewModel>();
            services.AddTransient<TimelineViewModel>();
            services.AddTransient<EntityInspectorViewModel>();
            services.AddTransient<EventListViewModel>();
            services.AddTransient<MainWindowViewModel>();

            _serviceProvider = services.BuildServiceProvider();

            // Seed sample data on startup
            var seeder = _serviceProvider.GetService<IDataSeeder>();
            seeder?.SeedAsync().GetAwaiter().GetResult();

            var vm = _serviceProvider.GetRequiredService<MainWindowViewModel>();

            desktop.MainWindow = new MainWindow
            {
                DataContext = vm
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
