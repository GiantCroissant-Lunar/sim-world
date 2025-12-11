using SimWorld.Geology.Abstractions;

namespace SimWorld.Events.Terrain;

/// <summary>
/// Event emitted when a terrain keyframe is first defined for a world (RFC-015 §5.1).
/// </summary>
/// <remarks>
/// This event occurs when a terrain keyframe is registered in the system.
/// It records the keyframe's configuration including tick, source, anchoring settings,
/// and heightfield checksum for traceability in the event log and world hash tree.
/// </remarks>
public record TerrainKeyframeRegisteredEvent
{
    /// <summary>
    /// Unique identifier for this keyframe.
    /// </summary>
    public required string KeyframeId { get; init; }

    /// <summary>
    /// The world this keyframe belongs to.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// Canonical tick at which this keyframe is considered active.
    /// </summary>
    public required long Tick { get; init; }

    /// <summary>
    /// Optional real-world age annotation (e.g., 100 million years before present).
    /// </summary>
    public double? AgeInMillionsOfYears { get; init; }

    /// <summary>
    /// Source of the terrain field data.
    /// </summary>
    public required TerrainKeyframeSourceKind SourceKind { get; init; }

    /// <summary>
    /// Reference to external dataset if SourceKind is ExternalDataset.
    /// </summary>
    public string? ExternalSourceId { get; init; }

    /// <summary>
    /// Version of the external dataset.
    /// </summary>
    public string? ExternalSourceVersion { get; init; }

    /// <summary>
    /// Hash for integrity verification of raw bytes.
    /// </summary>
    public required string HeightfieldChecksum { get; init; }

    /// <summary>
    /// Anchoring / blending configuration for simulation between keyframes.
    /// </summary>
    public required TerrainAnchoringConfig Anchoring { get; init; }

    /// <summary>
    /// Creates an event from a TerrainKeyframe.
    /// </summary>
    public static TerrainKeyframeRegisteredEvent FromKeyframe(TerrainKeyframe keyframe) => new()
    {
        KeyframeId = keyframe.Id,
        WorldId = keyframe.WorldId,
        Tick = keyframe.Tick,
        AgeInMillionsOfYears = keyframe.AgeInMillionsOfYears,
        SourceKind = keyframe.SourceKind,
        ExternalSourceId = keyframe.ExternalSourceId,
        ExternalSourceVersion = keyframe.ExternalSourceVersion,
        HeightfieldChecksum = keyframe.HeightfieldChecksum,
        Anchoring = keyframe.Anchoring
    };
}
