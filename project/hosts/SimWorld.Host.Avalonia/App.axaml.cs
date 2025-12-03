using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using SimWorld.Host.Avalonia.ViewModels;
using SimWorld.Host.Avalonia.Views;
using SimWorld.Host.Avalonia.Services;

namespace SimWorld.Host.Avalonia;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // TODO: Load fake data path from config or args
            var reader = new FakeWorldStateReader("fake_world.json");
            var vm = new MainWindowViewModel(reader);

            desktop.MainWindow = new MainWindow
            {
                DataContext = vm
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
