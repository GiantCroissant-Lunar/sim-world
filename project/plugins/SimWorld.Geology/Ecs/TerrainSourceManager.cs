using System;
using System.Collections.Concurrent;
using SimWorld.Geology.Abstractions;

namespace SimWorld.Geology.Ecs;

/// <summary>
/// Manages terrain source configurations, handling precedence between world-level defaults and region-level overrides.
/// </summary>
public class TerrainSourceManager
{
    private readonly ConcurrentDictionary<string, TerrainConfig> _regionOverrides = new();
    private TerrainConfig? _worldDefault;

    /// <summary>
    /// Sets the world-level default terrain configuration.
    /// </summary>
    public void SetWorldDefault(TerrainConfig config)
    {
        _worldDefault = config ?? throw new ArgumentNullException(nameof(config));
    }

    /// <summary>
    /// Sets a region-specific terrain configuration override.
    /// </summary>
    public void SetRegionOverride(string regionId, TerrainConfig config)
    {
        if (string.IsNullOrEmpty(regionId)) throw new ArgumentNullException(nameof(regionId));
        if (config is null) throw new ArgumentNullException(nameof(config));

        _regionOverrides[regionId] = config;
    }

    /// <summary>
    /// Gets the effective terrain configuration for a specific region.
    /// Returns the region override if present, otherwise the world default.
    /// </summary>
    public TerrainConfig GetEffectiveTerrainSource(string regionId)
    {
        if (string.IsNullOrEmpty(regionId)) throw new ArgumentNullException(nameof(regionId));

        if (_regionOverrides.TryGetValue(regionId, out var overrideConfig))
        {
            return overrideConfig;
        }

        return _worldDefault ?? throw new InvalidOperationException("World default terrain config not set.");
    }
}
