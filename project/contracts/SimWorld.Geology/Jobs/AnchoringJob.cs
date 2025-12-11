using System.Collections.Generic;
using SimWorld.Geology.Abstractions;
using SimWorld.WebGpu;

namespace SimWorld.Geology.Jobs;

/// <summary>
/// GPU job that applies anchoring constraints to a simulated heightfield (RFC-015 §7.3).
/// Blends the simulated terrain towards keyframe targets during interpolation.
/// </summary>
public record AnchoringJob : IGpuJob
{
    public string JobType => "Anchoring";

    /// <summary>Simulated heightfield buffer (read/write).</summary>
    public required int SimulatedBufferId { get; init; }

    /// <summary>Previous keyframe heightfield buffer (read-only).</summary>
    public required int PreviousKeyframeBufferId { get; init; }

    /// <summary>Next keyframe heightfield buffer (read-only).</summary>
    public required int NextKeyframeBufferId { get; init; }

    /// <summary>Grid width in cells.</summary>
    public required uint GridWidth { get; init; }

    /// <summary>Grid height in cells.</summary>
    public required uint GridHeight { get; init; }

    /// <summary>Interpolation fraction between keyframes (0..1).</summary>
    public required float InterpolationFraction { get; init; }

    /// <summary>Anchoring strength (0..1). 0=free tectonics, 1=hard lock to keyframes.</summary>
    public required float AnchorStrength { get; init; }

    /// <summary>Maximum drift in meters from target heightfield.</summary>
    public required float MaxDriftMeters { get; init; }

    /// <summary>Whether to lock bathymetry (prevent land↔ocean flips from anchoring).</summary>
    public required bool LockBathymetry { get; init; }

    /// <summary>Sea level in meters for bathymetry locking.</summary>
    public float SeaLevelMeters { get; init; } = 0.0f;

    /// <summary>Seed for deterministic computation.</summary>
    public required uint Seed { get; init; }

    uint IGpuJob.Seed => Seed;

    public IReadOnlyDictionary<string, object> Parameters => new Dictionary<string, object>
    {
        ["grid_width"] = GridWidth,
        ["grid_height"] = GridHeight,
        ["interpolation_fraction"] = InterpolationFraction,
        ["anchor_strength"] = AnchorStrength,
        ["max_drift_meters"] = MaxDriftMeters,
        ["lock_bathymetry"] = LockBathymetry ? 1u : 0u,
        ["sea_level_meters"] = SeaLevelMeters,
        ["seed"] = Seed
    };

    public IReadOnlyList<BufferBinding> InputBuffers => new[]
    {
        new BufferBinding("previous_keyframe", PreviousKeyframeBufferId, 0,
            (int)(GridWidth * GridHeight * sizeof(float)), BufferUsage.StorageReadOnly),
        new BufferBinding("next_keyframe", NextKeyframeBufferId, 0,
            (int)(GridWidth * GridHeight * sizeof(float)), BufferUsage.StorageReadOnly)
    };

    public IReadOnlyList<BufferBinding> OutputBuffers => new[]
    {
        new BufferBinding("simulated", SimulatedBufferId, 0,
            (int)(GridWidth * GridHeight * sizeof(float)), BufferUsage.Storage)
    };

    public (uint X, uint Y, uint Z) DispatchSize => (
        (GridWidth + 15) / 16,
        (GridHeight + 15) / 16,
        1
    );

    /// <summary>
    /// Creates an anchoring job from terrain keyframe service data.
    /// </summary>
    public static AnchoringJob Create(
        int simulatedBufferId,
        int previousKeyframeBufferId,
        int nextKeyframeBufferId,
        uint gridWidth,
        uint gridHeight,
        float interpolationFraction,
        float anchorStrength,
        float maxDriftMeters,
        bool lockBathymetry,
        uint seed,
        float seaLevelMeters = 0.0f)
    {
        return new AnchoringJob
        {
            SimulatedBufferId = simulatedBufferId,
            PreviousKeyframeBufferId = previousKeyframeBufferId,
            NextKeyframeBufferId = nextKeyframeBufferId,
            GridWidth = gridWidth,
            GridHeight = gridHeight,
            InterpolationFraction = interpolationFraction,
            AnchorStrength = anchorStrength,
            MaxDriftMeters = maxDriftMeters,
            LockBathymetry = lockBathymetry,
            SeaLevelMeters = seaLevelMeters,
            Seed = seed
        };
    }
}
