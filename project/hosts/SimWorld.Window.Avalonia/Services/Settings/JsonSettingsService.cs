using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace SimWorld.Window.Avalonia.Services.Settings;

/// <summary>
/// JSON file-based implementation of settings persistence.
/// RFC-014 Phase 3: Preferences/settings system.
/// </summary>
public sealed class JsonSettingsService : ISettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _settingsPath;
    private UserSettings _settings = new();

    public JsonSettingsService()
    {
        // Store settings in user's app data folder
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var simWorldFolder = Path.Combine(appDataPath, "SimWorld");
        Directory.CreateDirectory(simWorldFolder);
        _settingsPath = Path.Combine(simWorldFolder, "settings.json");
    }

    public UserSettings Settings => _settings;

    public async Task LoadAsync()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                var json = await File.ReadAllTextAsync(_settingsPath);
                _settings = JsonSerializer.Deserialize<UserSettings>(json, JsonOptions) ?? new UserSettings();
            }
        }
        catch (Exception)
        {
            // If loading fails, use defaults
            _settings = new UserSettings();
        }
    }

    public async Task SaveAsync()
    {
        try
        {
            var json = JsonSerializer.Serialize(_settings, JsonOptions);
            await File.WriteAllTextAsync(_settingsPath, json);
        }
        catch (Exception)
        {
            // Silently fail - settings are non-critical
        }
    }

    public void ResetToDefaults()
    {
        _settings = new UserSettings();
    }
}
