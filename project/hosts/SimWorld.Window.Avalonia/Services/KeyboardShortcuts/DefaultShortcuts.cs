using System;
using Avalonia.Input;
using MessagePipe;
using SimWorld.Window.Avalonia.Services.Settings;

namespace SimWorld.Window.Avalonia.Services.KeyboardShortcuts;

/// <summary>
/// Registers default keyboard shortcuts for the application.
/// RFC-014 Phase 3: Keyboard shortcuts.
/// </summary>
public static class DefaultShortcuts
{
    /// <summary>
    /// Registers all default shortcuts.
    /// </summary>
    public static void RegisterAll(
        KeyboardShortcutService shortcuts,
        ThemeService themeService,
        ISettingsService settingsService,
        IPublisher<UiCommand> commandPublisher)
    {
        // Theme toggle: Ctrl+T
        shortcuts.Register(
            Key.T, KeyModifiers.Control,
            "Toggle Theme",
            "Switch between dark and light themes",
            () => themeService.ToggleTheme());

        // Refresh: F5
        shortcuts.Register(
            Key.F5, KeyModifiers.None,
            "Refresh",
            "Refresh all views with current data",
            () => commandPublisher.Publish(new UiCommand("Refresh")));

        // Jump to tick: Ctrl+G
        shortcuts.Register(
            Key.G, KeyModifiers.Control,
            "Go to Tick",
            "Open dialog to jump to a specific tick",
            () => commandPublisher.Publish(new UiCommand("GoToTick")));

        // Toggle event list: Ctrl+E
        shortcuts.Register(
            Key.E, KeyModifiers.Control,
            "Toggle Event List",
            "Show/hide the event list panel",
            () =>
            {
                settingsService.Settings.ShowEventList = !settingsService.Settings.ShowEventList;
                commandPublisher.Publish(new UiCommand("TogglePanel", "EventList"));
            });

        // Toggle entity inspector: Ctrl+I
        shortcuts.Register(
            Key.I, KeyModifiers.Control,
            "Toggle Inspector",
            "Show/hide the entity inspector panel",
            () =>
            {
                settingsService.Settings.ShowEntityInspector = !settingsService.Settings.ShowEntityInspector;
                commandPublisher.Publish(new UiCommand("TogglePanel", "EntityInspector"));
            });

        // Toggle timeline: Ctrl+L
        shortcuts.Register(
            Key.L, KeyModifiers.Control,
            "Toggle Timeline",
            "Show/hide the timeline panel",
            () =>
            {
                settingsService.Settings.ShowTimeline = !settingsService.Settings.ShowTimeline;
                commandPublisher.Publish(new UiCommand("TogglePanel", "Timeline"));
            });

        // Zoom in: Ctrl++
        shortcuts.Register(
            Key.OemPlus, KeyModifiers.Control,
            "Zoom In",
            "Zoom in on the map",
            () => commandPublisher.Publish(new UiCommand("ZoomIn")));

        // Zoom out: Ctrl+-
        shortcuts.Register(
            Key.OemMinus, KeyModifiers.Control,
            "Zoom Out",
            "Zoom out on the map",
            () => commandPublisher.Publish(new UiCommand("ZoomOut")));

        // Reset zoom: Ctrl+0
        shortcuts.Register(
            Key.D0, KeyModifiers.Control,
            "Reset Zoom",
            "Reset map zoom to 100%",
            () => commandPublisher.Publish(new UiCommand("ResetZoom")));

        // Help: F1
        shortcuts.Register(
            Key.F1, KeyModifiers.None,
            "Help",
            "Show keyboard shortcuts help",
            () => commandPublisher.Publish(new UiCommand("ShowHelp")));

        // Save settings: Ctrl+S
        shortcuts.Register(
            Key.S, KeyModifiers.Control,
            "Save Settings",
            "Save current settings",
            async () => await settingsService.SaveAsync());

        // Play/Pause: Space
        shortcuts.Register(
            Key.Space, KeyModifiers.None,
            "Play/Pause",
            "Toggle simulation playback",
            () => commandPublisher.Publish(new UiCommand("TogglePlayback")));

        // Step forward: Right Arrow
        shortcuts.Register(
            Key.Right, KeyModifiers.Control,
            "Step Forward",
            "Advance one tick",
            () => commandPublisher.Publish(new UiCommand("StepForward")));

        // Step backward: Left Arrow
        shortcuts.Register(
            Key.Left, KeyModifiers.Control,
            "Step Backward",
            "Go back one tick",
            () => commandPublisher.Publish(new UiCommand("StepBackward")));
    }
}

/// <summary>
/// Command published to trigger UI actions from keyboard shortcuts.
/// </summary>
public sealed record UiCommand(string Command, string? Parameter = null);
