using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Window.Avalonia.Services.KeyboardShortcuts;
using SimWorld.Window.Avalonia.Services.Settings;
using SimWorld.WorldCreation;

namespace SimWorld.Window.Avalonia.Views;

public partial class MainWindow : global::Avalonia.Controls.Window
{
    private ThemeService? _themeService;
    private KeyboardShortcutService? _shortcutService;
    private ISettingsService? _settingsService;
    private IWorldCreationPipeline? _worldCreationPipeline;
    private Action<string>? _onWorldCreated;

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
        ISettingsService settingsService,
        IWorldCreationPipeline? worldCreationPipeline = null,
        Action<string>? onWorldCreated = null)
    {
        _themeService = themeService;
        _shortcutService = shortcutService;
        _settingsService = settingsService;
        _worldCreationPipeline = worldCreationPipeline;
        _onWorldCreated = onWorldCreated;

        // Set up debug log listener
        SetupDebugLogListener();

        // Wire up button handlers
        ThemeToggleButton.Click += OnThemeToggleClick;
        HelpButton.Click += OnHelpClick;
        GenerateWorldButton.Click += OnGenerateWorldClick;
        DebugLogToggleButton.Click += OnDebugLogToggleClick;

        // Apply initial panel visibility from settings
        ApplyPanelVisibility();
    }

    private void SetupDebugLogListener()
    {
        // Just keep the textbox ready - we'll log directly to it
        DebugLogTextBox.Text = "Debug Log (click 📋 Debug Log button to show/hide)\n" + new string('=', 60) + "\n";
    }

    private void OnDebugLogToggleClick(object? sender, RoutedEventArgs e)
    {
        DebugLogPanel.IsVisible = !DebugLogPanel.IsVisible;
    }

    public void LogDebug(string message)
    {
        global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            DebugLogTextBox.Text += $"[{DateTime.Now:HH:mm:ss}] {message}\n";
        });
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

    private async void OnGenerateWorldClick(object? sender, RoutedEventArgs e)
    {
        if (_worldCreationPipeline is null)
        {
            WorldIdText.Text = "[Pipeline not available]";
            return;
        }

        GenerateWorldButton.IsEnabled = false;
        WorldIdText.Text = "[Generating...]";

        try
        {
            LogDebug("=== Starting World Generation ===");

            // Use a reasonable seed value (current time in seconds modulo int.MaxValue to avoid overflow)
            var seed = (long)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() % int.MaxValue);
            LogDebug($"Using seed: {seed}");

            var config = WorldPresets.EarthLike("Generated World", seed);
            var result = await _worldCreationPipeline.CreateWorldAsync(config, CancellationToken.None);

            LogDebug($"World generation completed. Success: {result.Success}");

            if (result.Success)
            {
                WorldIdText.Text = result.WorldId;
                TickText.Text = "1"; // Regions are created at tick 1
                LogDebug($"World ID: {result.WorldId}");
                LogDebug($"Total events: {result.TotalEventCount}");
                LogDebug($"Calling onWorldCreated callback...");
                _onWorldCreated?.Invoke(result.WorldId);
                LogDebug("Callback completed");
            }
            else
            {
                var allErrors = new List<string>(result.Errors);
                foreach (var stage in result.StageResults.Values)
                {
                    if (!stage.Success)
                    {
                        allErrors.Add($"{stage.Stage}: {string.Join("; ", stage.Errors)}");
                    }
                }
                WorldIdText.Text = $"[Failed: {string.Join(" | ", allErrors)}]";
            }
        }
        catch (Exception ex)
        {
            WorldIdText.Text = $"[Error: {ex.Message}]";
            System.Diagnostics.Debug.WriteLine($"World creation exception: {ex}");
        }
        finally
        {
            GenerateWorldButton.IsEnabled = true;
        }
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
