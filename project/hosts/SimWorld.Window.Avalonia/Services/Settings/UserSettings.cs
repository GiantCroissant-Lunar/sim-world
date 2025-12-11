using System.Text.Json.Serialization;

namespace SimWorld.Window.Avalonia.Services.Settings;

/// <summary>
/// User preferences that are persisted between sessions.
/// RFC-014 Phase 3: Preferences/settings system.
/// </summary>
public sealed class UserSettings
{
    /// <summary>
    /// Current theme variant (Dark, Light, or System).
    /// </summary>
    public string Theme { get; set; } = "Dark";

    /// <summary>
    /// Default world ID to load on startup.
    /// </summary>
    public string? DefaultWorldId { get; set; }

    /// <summary>
    /// Whether to show the event list panel.
    /// </summary>
    public bool ShowEventList { get; set; } = true;

    /// <summary>
    /// Whether to show the entity inspector panel.
    /// </summary>
    public bool ShowEntityInspector { get; set; } = true;

    /// <summary>
    /// Whether to show the timeline panel.
    /// </summary>
    public bool ShowTimeline { get; set; } = true;

    /// <summary>
    /// Number of events to display in the event list.
    /// </summary>
    public int EventListPageSize { get; set; } = 100;

    /// <summary>
    /// Whether to auto-refresh data when tick changes.
    /// </summary>
    public bool AutoRefreshOnTickChange { get; set; } = true;

    /// <summary>
    /// Map zoom level (1.0 = 100%).
    /// </summary>
    public double MapZoomLevel { get; set; } = 1.0;

    /// <summary>
    /// Map center X coordinate.
    /// </summary>
    public double MapCenterX { get; set; } = 0;

    /// <summary>
    /// Map center Y coordinate.
    /// </summary>
    public double MapCenterY { get; set; } = 0;

    /// <summary>
    /// Active map layer for rendering.
    /// </summary>
    public string ActiveMapLayer { get; set; } = "Biome";

    /// <summary>
    /// Window width.
    /// </summary>
    public double WindowWidth { get; set; } = 1200;

    /// <summary>
    /// Window height.
    /// </summary>
    public double WindowHeight { get; set; } = 800;

    /// <summary>
    /// Whether the window was maximized.
    /// </summary>
    public bool WindowMaximized { get; set; } = false;
}
