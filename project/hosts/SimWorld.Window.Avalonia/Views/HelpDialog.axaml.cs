using System.Collections.Generic;
using Avalonia.Interactivity;
using SimWorld.Window.Avalonia.Services.KeyboardShortcuts;

namespace SimWorld.Window.Avalonia.Views;

public partial class HelpDialog : global::Avalonia.Controls.Window
{
    public HelpDialog()
    {
        InitializeComponent();
    }

    public HelpDialog(IEnumerable<ShortcutInfo> shortcuts) : this()
    {
        ShortcutsList.ItemsSource = shortcuts;
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}
