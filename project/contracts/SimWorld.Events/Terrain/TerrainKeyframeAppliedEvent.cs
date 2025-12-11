namespace SimWorld.Events.Terrain;

/// <summary>
/// Event representing the moment in simulation when a keyframe's terrain becomes
/// the active reference for anchoring (RFC-015 §5.2).
/// </summary>
/// <remarks>
/// Normally emitted once, when simulation crosses that keyframe's tick.
/// Used by debugging tools and replay to understand when anchoring constraints changed.
/// </remarks>
public record TerrainKeyframeAppliedEvent
{
    /// <summary>
    /// Unique identifier for the applied keyframe.
    /// </summary>
    public required string KeyframeId { get; init; }

    /// <summary>
    /// The world this keyframe belongs to.
    /// </summary>
    public required string WorldId { get; init; }

    /// <summary>
    /// Canonical tick from which this keyframe is active.
    /// </summary>
    public required long ActiveFromTick { get; init; }

    /// <summary>
    /// ID of the next keyframe in the timeline, if any.
    /// </summary>
    public string? NextKeyframeId { get; init; }

    /// <summary>
    /// ID of the previous keyframe in the timeline, if any.
    /// </summary>
    public string? PreviousKeyframeId { get; init; }
}
