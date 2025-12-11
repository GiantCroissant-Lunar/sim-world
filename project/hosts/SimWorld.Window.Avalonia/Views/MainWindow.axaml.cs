using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Window.Avalonia.Services.KeyboardShortcuts;
using SimWorld.Window.Avalonia.Services.Settings;

namespace SimWorld.Window.Avalonia.Views;

public partial class MainWindow : global::Avalonia.Controls.Window
{
    private ThemeService? _themeService;
    private KeyboardShortcutService? _shortcutService;
    private ISettingsService? _settingsService;

    public MainWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Injects services for button handling.
    /// Called from App.axaml.cs after construction.
    /// </summary>
    public void InjectServices(
        ThemeService themeService,
        KeyboardShortcutService shortcutService,
        ISettingsService settingsService)
    {
        _themeService = themeService;
        _shortcutService = shortcutService;
        _settingsService = settingsService;

        // Wire up button handlers
        ThemeToggleButton.Click += OnThemeToggleClick;
        HelpButton.Click += OnHelpClick;

        // Apply initial panel visibility from settings
        ApplyPanelVisibility();
    }

    private void OnThemeToggleClick(object? sender, RoutedEventArgs e)
    {
        _themeService?.ToggleTheme();
    }

    private async void OnHelpClick(object? sender, RoutedEventArgs e)
    {
        if (_shortcutService is null) return;

        var dialog = new HelpDialog(_shortcutService.GetAllShortcuts());
        await dialog.ShowDialog(this);
    }

    /// <summary>
    /// Toggles panel visibility based on panel name.
    /// </summary>
    public void TogglePanel(string panelName)
    {
        switch (panelName)
        {
            case "EventList":
                EventListPanel.IsVisible = !EventListPanel.IsVisible;
                break;
            case "EntityInspector":
                EntityInspectorPanel.IsVisible = !EntityInspectorPanel.IsVisible;
                break;
            case "Timeline":
                TimelinePanel.IsVisible = !TimelinePanel.IsVisible;
                break;
        }
    }

    private void ApplyPanelVisibility()
    {
        if (_settingsService is null) return;

        EventListPanel.IsVisible = _settingsService.Settings.ShowEventList;
        EntityInspectorPanel.IsVisible = _settingsService.Settings.ShowEntityInspector;
        TimelinePanel.IsVisible = _settingsService.Settings.ShowTimeline;
    }
}
