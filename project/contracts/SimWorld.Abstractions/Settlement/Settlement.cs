using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Abstractions.Settlement;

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
    Metropolis,

    /// <summary>
    /// Fortified military settlement.
    /// </summary>
    Fort,

    /// <summary>
    /// Religious center settlement.
    /// </summary>
    Temple,

    /// <summary>
    /// Trade-focused settlement.
    /// </summary>
    TradingPost,

    /// <summary>
    /// Agricultural settlement.
    /// </summary>
    Farm,

    /// <summary>
    /// Mining settlement.
    /// </summary>
    Mine,

    /// <summary>
    /// Port settlement.
    /// </summary>
    Port
}

/// <summary>
/// Represents a population history entry for a settlement.
/// </summary>
public sealed record PopulationHistoryEntry
{
    /// <summary>
    /// Tick when this population was recorded.
    /// </summary>
    public required long Tick { get; init; }

    /// <summary>
    /// Population count at this tick.
    /// </summary>
    public required long Population { get; init; }

    /// <summary>
    /// Reason for population change.
    /// </summary>
    public string? Reason { get; init; }
}

/// <summary>
/// Represents a settlement in the world.
/// </summary>
public sealed record SettlementSummary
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
    /// Type/classification of the settlement.
    /// </summary>
    public required SettlementType Type { get; init; }

    /// <summary>
    /// ID of the region where this settlement is located.
    /// </summary>
    public required string RegionId { get; init; }

    /// <summary>
    /// ID of the dominant culture in this settlement.
    /// </summary>
    public required string DominantCultureId { get; init; }

    /// <summary>
    /// ID of the state controlling this settlement, if any.
    /// </summary>
    public string? ControllingStateId { get; init; }

    /// <summary>
    /// Current population of the settlement.
    /// </summary>
    public required long Population { get; init; }

    /// <summary>
    /// Latitude coordinate of the settlement.
    /// </summary>
    public required double Latitude { get; init; }

    /// <summary>
    /// Longitude coordinate of the settlement.
    /// </summary>
    public required double Longitude { get; init; }

    /// <summary>
    /// Elevation of the settlement in meters.
    /// </summary>
    public required double Elevation { get; init; }

    /// <summary>
    /// Tick when this settlement was founded.
    /// </summary>
    public required long FoundedTick { get; init; }

    /// <summary>
    /// Tick when settlement ended (if applicable).
    /// </summary>
    public long? EndTick { get; init; }

    /// <summary>
    /// Whether this settlement is a capital of its state.
    /// </summary>
    public required bool IsCapital { get; init; }

    /// <summary>
    /// Historical population data.
    /// </summary>
    public IReadOnlyList<PopulationHistoryEntry> PopulationHistory { get; init; } = Array.Empty<PopulationHistoryEntry>();

    /// <summary>
    /// Maximum sustainable population.
    /// </summary>
    public required long CarryingCapacity { get; init; }

    /// <summary>
    /// Annual population growth rate.
    /// </summary>
    public required double GrowthRate { get; init; }

    /// <summary>
    /// Economic prosperity level (0.0 to 1.0).
    /// </summary>
    public required double Prosperity { get; init; }

    /// <summary>
    /// IDs of trade routes connected to this settlement.
    /// </summary>
    public IReadOnlyList<string> TradeRouteIds { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Additional notes about the settlement.
    /// </summary>
    public string? Notes { get; init; }

    /// <summary>
    /// Schema version for migration support.
    /// </summary>
    public int SchemaVersion { get; init; } = 1;
}
