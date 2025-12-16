using System.Collections.Concurrent;
using SimWorld.Geology.Abstractions;

namespace SimWorld.Geology.Services;

/// <summary>
/// Implementation of <see cref="ITerrainKeyframeService"/> for managing terrain keyframe data.
/// </summary>
public class TerrainKeyframeService : ITerrainKeyframeService
{
    private readonly ConcurrentDictionary<string, TerrainKeyframe> _keyframes = new();
    private readonly ConcurrentDictionary<string, TerrainTimeline> _timelines = new();
    private readonly ConcurrentDictionary<string, TerrainConfig> _worldConfigs = new();

    /// <inheritdoc />
    public (TerrainKeyframe? Previous, TerrainKeyframe? Next, float Fraction) GetActiveInterval(string worldId, long tick)
    {
        var timeline = GetTimeline(worldId);
        if (timeline is null)
        {
            return (null, null, 0f);
        }

        return timeline.GetInterval(tick);
    }

    /// <inheritdoc />
    public TerrainAnchoringConfig GetAnchoringConfig(string worldId, long tick)
    {
        var (previous, next, fraction) = GetActiveInterval(worldId, tick);

        // No keyframes - return default (no anchoring)
        if (previous is null && next is null)
        {
            return TerrainAnchoringConfig.None;
        }

        // Before first keyframe - use first keyframe's anchoring
        if (previous is null && next is not null)
        {
            return next.Anchoring;
        }

        // After last keyframe - check extrapolation mode
        if (next is null && previous is not null)
        {
            if (_worldConfigs.TryGetValue(worldId, out var config) &&
                config.ExtrapolationMode == TerrainExtrapolationMode.FreeTectonics)
            {
                return TerrainAnchoringConfig.None;
            }
            return previous.Anchoring;
        }

        // Between keyframes - interpolate anchoring configs
        if (previous is not null && next is not null)
        {
            return InterpolateAnchoring(previous.Anchoring, next.Anchoring, fraction);
        }

        return TerrainAnchoringConfig.Default;
    }

    /// <inheritdoc />
    public TerrainTimeline? GetTimeline(string worldId)
    {
        if (_timelines.TryGetValue(worldId, out var timeline))
        {
            return timeline;
        }

        // Build timeline from keyframes
        var worldKeyframes = _keyframes.Values
            .Where(k => k.WorldId == worldId)
            .ToList();

        if (worldKeyframes.Count == 0)
        {
            return null;
        }

        var newTimeline = TerrainTimeline.FromKeyframes(worldId, worldKeyframes);
        _timelines[worldId] = newTimeline;
        return newTimeline;
    }

    /// <inheritdoc />
    public Task<bool> RegisterKeyframeAsync(TerrainKeyframe keyframe, CancellationToken cancellationToken = default)
    {
        if (_keyframes.TryAdd(keyframe.Id, keyframe))
        {
            // Invalidate cached timeline for this world
            _timelines.TryRemove(keyframe.WorldId, out _);
            return Task.FromResult(true);
        }
        return Task.FromResult(false);
    }

    /// <inheritdoc />
    public Task<TerrainKeyframe?> GetKeyframeAsync(string keyframeId, CancellationToken cancellationToken = default)
    {
        _keyframes.TryGetValue(keyframeId, out var keyframe);
        return Task.FromResult(keyframe);
    }

    /// <inheritdoc />
    public IReadOnlyList<TerrainKeyframe> GetCrossedKeyframes(string worldId, long previousTick, long currentTick)
    {
        var timeline = GetTimeline(worldId);
        if (timeline is null)
        {
            return Array.Empty<TerrainKeyframe>();
        }

        return timeline.Keyframes
            .Where(k => k.Tick > previousTick && k.Tick <= currentTick)
            .ToList();
    }

    /// <summary>
    /// Sets the terrain configuration for a world.
    /// </summary>
    public void SetWorldConfig(string worldId, TerrainConfig config)
    {
        _worldConfigs[worldId] = config;

        // If config has keyframes, register them
        if (config.Keyframes is not null)
        {
            foreach (var keyframe in config.Keyframes)
            {
                _keyframes.TryAdd(keyframe.Id, keyframe);
            }
            _timelines.TryRemove(worldId, out _);
        }
    }

    private static TerrainAnchoringConfig InterpolateAnchoring(
        TerrainAnchoringConfig a,
        TerrainAnchoringConfig b,
        float fraction)
    {
        return new TerrainAnchoringConfig
        {
            AnchorStrength = Lerp(a.AnchorStrength, b.AnchorStrength, fraction),
            MaxDriftClu = Lerp(a.MaxDriftClu, b.MaxDriftClu, fraction),
            LockBathymetry = fraction < 0.5f ? a.LockBathymetry : b.LockBathymetry
        };
    }

    private static float Lerp(float a, float b, float t) => a + (b - a) * t;
}
