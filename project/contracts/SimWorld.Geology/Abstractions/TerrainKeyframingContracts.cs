using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Geology.Abstractions;

/// <summary>
/// Describes an immutable terrain keyframe used for geological timelines (RFC-015).
/// </summary>
public sealed record TerrainKeyframe
{
    public required string Id { get; init; }
    public required string WorldId { get; init; }
    public required long Tick { get; init; }

    public double? AgeInMillionsOfYears { get; init; }

    public required TerrainKeyframeSourceKind SourceKind { get; init; }
    public string? ExternalSourceId { get; init; }
    public string? ExternalSourceVersion { get; init; }

    public required string HeightfieldChecksum { get; init; }

    public TerrainAnchoringConfig Anchoring { get; init; } = TerrainAnchoringConfig.Default;
}

/// <summary>
/// Timeline helper for terrain keyframes. Provides interval lookup and basic metadata.
/// </summary>
public sealed class TerrainTimeline
{
    private readonly List<TerrainKeyframe> _keyframes;

    private TerrainTimeline(string worldId, List<TerrainKeyframe> keyframes)
    {
        WorldId = worldId;
        _keyframes = keyframes;
    }

    public string WorldId { get; }

    public IReadOnlyList<TerrainKeyframe> Keyframes => _keyframes;

    public long? EarliestTick => _keyframes.Count == 0 ? (long?)null : _keyframes[0].Tick;

    public long? LatestTick => _keyframes.Count == 0 ? (long?)null : _keyframes[^1].Tick;

    public static TerrainTimeline FromKeyframes(string worldId, IEnumerable<TerrainKeyframe> keyframes)
    {
        if (worldId is null) throw new ArgumentNullException(nameof(worldId));
        if (keyframes is null) throw new ArgumentNullException(nameof(keyframes));

        var list = keyframes
            .OrderBy(k => k.Tick)
            .ToList();

        return new TerrainTimeline(worldId, list);
    }

    /// <summary>
    /// Returns the keyframes immediately before and after the given tick, plus interpolation fraction.
    /// </summary>
    public (TerrainKeyframe? Previous, TerrainKeyframe? Next, float Fraction) GetInterval(long tick)
    {
        if (_keyframes.Count == 0)
        {
            return (null, null, 0f);
        }

        TerrainKeyframe? previous = null;
        TerrainKeyframe? next = null;

        foreach (var kf in _keyframes)
        {
            if (kf.Tick <= tick)
            {
                previous = kf;
            }

            if (kf.Tick >= tick)
            {
                next = kf;
                break;
            }
        }

        if (previous is null)
        {
            // Before first keyframe
            next = _keyframes[0];
            return (null, next, 0f);
        }

        if (next is null)
        {
            // After last keyframe
            previous = _keyframes[^1];
            return (previous, null, 0f);
        }

        var span = next.Tick - previous.Tick;
        if (span <= 0)
        {
            return (previous, next, 0f);
        }

        var fraction = (float)((tick - previous.Tick) / (double)span);
        return (previous, next, fraction);
    }
}

/// <summary>
/// Service responsible for managing terrain keyframes and timelines.
/// </summary>
public interface ITerrainKeyframeService
{
    (TerrainKeyframe? Previous, TerrainKeyframe? Next, float Fraction) GetActiveInterval(string worldId, long tick);

    TerrainAnchoringConfig GetAnchoringConfig(string worldId, long tick);

    TerrainTimeline? GetTimeline(string worldId);

    Task<bool> RegisterKeyframeAsync(TerrainKeyframe keyframe, CancellationToken cancellationToken = default);

    Task<TerrainKeyframe?> GetKeyframeAsync(string keyframeId, CancellationToken cancellationToken = default);

    IReadOnlyList<TerrainKeyframe> GetCrossedKeyframes(string worldId, long previousTick, long currentTick);
}

/// <summary>
/// Buffer handle for heightfield data backing a terrain keyframe.
/// </summary>
public sealed record KeyframeBuffer
{
    public required int BufferId { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }

    /// <summary>
    /// True when the primary representation lives on GPU; false when only CPU data is available.
    /// </summary>
    public bool IsGpuResident { get; init; }

    /// <summary>
    /// CPU-side copy of the heightfield data (row-major order, length = Width * Height).
    /// </summary>
    public float[] CpuData { get; init; } = Array.Empty<float>();
}

/// <summary>
/// Abstraction over storage for heightfield buffers keyed by terrain keyframe.
/// </summary>
public interface IHeightfieldKeyframeStore
{
    Task<KeyframeBuffer> GetKeyframeBufferAsync(string keyframeId, CancellationToken cancellationToken = default);

    Task PreloadIntervalAsync(string worldId, long tick, CancellationToken cancellationToken = default);

    void ReleaseKeyframeBuffer(string keyframeId);

    Task StoreKeyframeDataAsync(
        string keyframeId,
        float[] heightfieldData,
        int width,
        int height,
        CancellationToken cancellationToken = default);

    bool IsKeyframeLoaded(string keyframeId);
}
