using SimWorld.Abstractions.Time;

namespace SimWorld.Abstractions.Settlement;

/// <summary>
/// Status of a settlement in the simulation.
/// </summary>
public enum SettlementStatus
{
    /// <summary>
    /// Settlement is active and populated.
    /// </summary>
    Active,

    /// <summary>
    /// Settlement is abandoned but structures remain.
    /// </summary>
    Abandoned,

    /// <summary>
    /// Settlement has been destroyed.
    /// </summary>
    Destroyed,

    /// <summary>
    /// Settlement is being rebuilt.
    /// </summary>
    Rebuilding
}

/// <summary>
/// Types of settlements in the simulation.
/// </summary>
public enum SettlementType
{
    /// <summary>
    /// Small rural settlement, typically under 1000 people.
    /// </summary>
    Village,

    /// <summary>
    /// Medium-sized settlement, 1000-10000 people.
    /// </summary>
    Town,

    /// <summary>
    /// Large urban center, 10000-100000 people.
    /// </summary>
    City,

    /// <summary>
    /// Very large urban center, over 100000 people.
    /// </summary>
    Metropolis
}

/// <summary>
/// Represents a settlement in the world.
/// </summary>
public sealed record Settlement
{
    /// <summary>
    /// Unique identifier for the settlement.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Name of the settlement.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// ID of the region where this settlement is located.
    /// </summary>
    public required string RegionId { get; init; }

    /// <summary>
    /// ID of the primary culture of this settlement.
    /// </summary>
    public required string CultureId { get; init; }

    /// <summary>
    /// Current population of the settlement.
    /// </summary>
    public required long Population { get; init; }

    /// <summary>
    /// Tick when this settlement was founded.
    /// </summary>
    public required CanonicalTick FoundedTick { get; init; }

    /// <summary>
    /// Current status of the settlement.
    /// </summary>
    public required SettlementStatus Status { get; init; }

    /// <summary>
    /// Type/classification of the settlement based on size.
    /// </summary>
    public required SettlementType Type { get; init; }

    /// <summary>
    /// ID of the state this settlement belongs to, if any.
    /// </summary>
    public string? StateId { get; init; }

    /// <summary>
    /// Whether this settlement is a capital of its state.
    /// </summary>
    public bool IsCapital { get; init; }

    /// <summary>
    /// Languages spoken in this settlement (language ID to speaker count).
    /// </summary>
    public Dictionary<string, long> Languages { get; init; } = new();

    /// <summary>
    /// Tick when the settlement was abandoned (if applicable).
    /// </summary>
    public CanonicalTick? AbandonedTick { get; init; }

    /// <summary>
    /// Schema version for migration support.
    /// </summary>
    public int SchemaVersion { get; init; } = 1;
}
