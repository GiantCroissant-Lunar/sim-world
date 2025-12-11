namespace SimWorld.Settlement.Events;

/// <summary>
/// Settlement domain event type constants.
/// Defines all domain-specific event types for the Settlement domain per RFC-022 domain-sliced organization.
/// </summary>
public static class SettlementEventTypes
{
    /// <summary>
    /// A new settlement has been founded.
    /// Domain: Settlement, Entity: Settlement
    /// </summary>
    public const string SettlementFounded = "SettlementFounded";

    /// <summary>
    /// Settlement population grew.
    /// Domain: Settlement, Entity: Settlement
    /// </summary>
    public const string PopulationGrowth = "PopulationGrowth";

    /// <summary>
    /// Settlement population declined.
    /// Domain: Settlement, Entity: Settlement
    /// </summary>
    public const string PopulationDecline = "PopulationDecline";

    /// <summary>
    /// Settlement was destroyed.
    /// Domain: Settlement, Entity: Settlement
    /// </summary>
    public const string SettlementDestroyed = "SettlementDestroyed";

    /// <summary>
    /// Settlement was rebuilt after destruction.
    /// Domain: Settlement, Entity: Settlement
    /// </summary>
    public const string SettlementRebuilt = "SettlementRebuilt";

    /// <summary>
    /// Settlement upgraded to a higher type (e.g., village to town).
    /// Domain: Settlement, Entity: Settlement
    /// </summary>
    public const string SettlementUpgraded = "SettlementUpgraded";

    /// <summary>
    /// Settlement downgraded to a lower type.
    /// Domain: Settlement, Entity: Settlement
    /// </summary>
    public const string SettlementDowngraded = "SettlementDowngraded";

    /// <summary>
    /// Settlement was renamed.
    /// Domain: Settlement, Entity: Settlement
    /// </summary>
    public const string SettlementRenamed = "SettlementRenamed";

    /// <summary>
    /// Settlement changed ownership (culture or state).
    /// Domain: Settlement, Entity: Settlement
    /// </summary>
    public const string SettlementOwnershipChanged = "SettlementOwnershipChanged";

    /// <summary>
    /// Settlement expanded its boundaries.
    /// Domain: Settlement, Entity: Settlement
    /// </summary>
    public const string SettlementExpanded = "SettlementExpanded";

    /// <summary>
    /// Infrastructure built in settlement.
    /// Domain: Settlement, Entity: Settlement
    /// </summary>
    public const string InfrastructureBuilt = "InfrastructureBuilt";
}

/// <summary>
/// Event payload for settlement founded event.
/// </summary>
public record SettlementFoundedPayload
{
    /// <summary>
    /// ID of the new settlement.
    /// </summary>
    public required string SettlementId { get; init; }

    /// <summary>
    /// Name of the settlement.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Type of settlement (e.g., "Village", "Town", "City").
    /// </summary>
    public required string SettlementType { get; init; }

    /// <summary>
    /// ID of the region where the settlement is located.
    /// </summary>
    public required string RegionId { get; init; }

    /// <summary>
    /// ID of the founding culture.
    /// </summary>
    public required string FoundingCultureId { get; init; }

    /// <summary>
    /// Initial population.
    /// </summary>
    public required long InitialPopulation { get; init; }

    /// <summary>
    /// Position X coordinate in canonical units.
    /// </summary>
    public double? PositionX { get; init; }

    /// <summary>
    /// Position Y coordinate in canonical units.
    /// </summary>
    public double? PositionY { get; init; }
}

/// <summary>
/// Event payload for population growth event.
/// </summary>
public record PopulationGrowthPayload
{
    /// <summary>
    /// ID of the settlement.
    /// </summary>
    public required string SettlementId { get; init; }

    /// <summary>
    /// Previous population.
    /// </summary>
    public required long PreviousPopulation { get; init; }

    /// <summary>
    /// New population.
    /// </summary>
    public required long NewPopulation { get; init; }

    /// <summary>
    /// Growth rate as a percentage.
    /// </summary>
    public double? GrowthRate { get; init; }

    /// <summary>
    /// Cause of growth (e.g., "natural", "immigration", "conquest").
    /// </summary>
    public string? Cause { get; init; }
}

/// <summary>
/// Event payload for population decline event.
/// </summary>
public record PopulationDeclinePayload
{
    /// <summary>
    /// ID of the settlement.
    /// </summary>
    public required string SettlementId { get; init; }

    /// <summary>
    /// Previous population.
    /// </summary>
    public required long PreviousPopulation { get; init; }

    /// <summary>
    /// New population.
    /// </summary>
    public required long NewPopulation { get; init; }

    /// <summary>
    /// Cause of decline (e.g., "famine", "plague", "war", "emigration").
    /// </summary>
    public required string Cause { get; init; }

    /// <summary>
    /// Decline rate as a percentage.
    /// </summary>
    public double? DeclineRate { get; init; }
}

/// <summary>
/// Event payload for settlement destroyed event.
/// </summary>
public record SettlementDestroyedPayload
{
    /// <summary>
    /// ID of the destroyed settlement.
    /// </summary>
    public required string SettlementId { get; init; }

    /// <summary>
    /// Cause of destruction (e.g., "war", "natural_disaster", "abandonment").
    /// </summary>
    public required string Cause { get; init; }

    /// <summary>
    /// Population at time of destruction.
    /// </summary>
    public long? FinalPopulation { get; init; }

    /// <summary>
    /// ID of the attacking culture/state if applicable.
    /// </summary>
    public string? DestroyedBy { get; init; }

    /// <summary>
    /// Whether the settlement can be rebuilt.
    /// </summary>
    public bool CanBeRebuilt { get; init; }
}

/// <summary>
/// Event payload for settlement rebuilt event.
/// </summary>
public record SettlementRebuiltPayload
{
    /// <summary>
    /// ID of the rebuilt settlement.
    /// </summary>
    public required string SettlementId { get; init; }

    /// <summary>
    /// ID of the culture that rebuilt it.
    /// </summary>
    public required string RebuiltByCultureId { get; init; }

    /// <summary>
    /// New name if renamed.
    /// </summary>
    public string? NewName { get; init; }

    /// <summary>
    /// Initial population after rebuilding.
    /// </summary>
    public required long InitialPopulation { get; init; }

    /// <summary>
    /// Ticks since destruction.
    /// </summary>
    public long? TicksSinceDestruction { get; init; }
}

/// <summary>
/// Event payload for settlement upgraded event.
/// </summary>
public record SettlementUpgradedPayload
{
    /// <summary>
    /// ID of the settlement.
    /// </summary>
    public required string SettlementId { get; init; }

    /// <summary>
    /// Previous settlement type.
    /// </summary>
    public required string PreviousType { get; init; }

    /// <summary>
    /// New settlement type.
    /// </summary>
    public required string NewType { get; init; }

    /// <summary>
    /// Population at time of upgrade.
    /// </summary>
    public long? PopulationAtUpgrade { get; init; }
}

/// <summary>
/// Event payload for settlement renamed event.
/// </summary>
public record SettlementRenamedPayload
{
    /// <summary>
    /// ID of the settlement.
    /// </summary>
    public required string SettlementId { get; init; }

    /// <summary>
    /// Previous name.
    /// </summary>
    public required string PreviousName { get; init; }

    /// <summary>
    /// New name.
    /// </summary>
    public required string NewName { get; init; }

    /// <summary>
    /// Reason for renaming (e.g., "conquest", "cultural_shift", "ruler_honor").
    /// </summary>
    public string? Reason { get; init; }

    /// <summary>
    /// Culture that renamed it.
    /// </summary>
    public string? RenamedByCultureId { get; init; }
}

/// <summary>
/// Event payload for settlement ownership changed event.
/// </summary>
public record SettlementOwnershipChangedPayload
{
    /// <summary>
    /// ID of the settlement.
    /// </summary>
    public required string SettlementId { get; init; }

    /// <summary>
    /// ID of the previous owning culture/state.
    /// </summary>
    public required string PreviousOwnerId { get; init; }

    /// <summary>
    /// ID of the new owning culture/state.
    /// </summary>
    public required string NewOwnerId { get; init; }

    /// <summary>
    /// How ownership changed (e.g., "conquest", "purchase", "inheritance", "treaty").
    /// </summary>
    public required string TransferMethod { get; init; }
}
