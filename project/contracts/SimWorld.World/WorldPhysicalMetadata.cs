using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Abstractions;

/// <summary>
/// Physical metadata about a world's scale and temporal state.
/// Separate from versioning/migration metadata (WorldMetadata in SimWorld.Events.Versioning).
/// Per RFC-004 §5.1.
/// </summary>
public sealed record WorldPhysicalMetadata
{
    /// <summary>
    /// Unique identifier for the world.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Human-readable name for the world.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Random seed used for world generation determinism.
    /// </summary>
    public required long Seed { get; init; }

    /// <summary>
    /// Defines how canonical spatial units map to real-world measurements.
    /// </summary>
    public required CanonicalScale CanonicalScale { get; init; }

    /// <summary>
    /// Canonical tick when the world was created (typically 0 for genesis).
    /// </summary>
    public CanonicalTick CreatedTick { get; init; } = CanonicalTick.Genesis;

    /// <summary>
    /// Current simulation tick of the world.
    /// </summary>
    public required CanonicalTick CurrentTick { get; init; }

    /// <summary>
    /// Size of the Primordial vocabulary generated at genesis.
    /// </summary>
    public int? PrimordialVocabularySize { get; init; }
}
