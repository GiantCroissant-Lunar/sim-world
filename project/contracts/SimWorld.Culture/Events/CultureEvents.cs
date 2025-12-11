namespace SimWorld.Culture.Events;

/// <summary>
/// Culture domain event type constants.
/// Defines all domain-specific event types for the Culture domain per RFC-022 domain-sliced organization.
/// </summary>
public static class CultureEventTypes
{
    /// <summary>
    /// A new culture emerged.
    /// Domain: Culture, Entity: Culture
    /// </summary>
    public const string CultureEmergence = "CultureEmergence";

    /// <summary>
    /// A culture split into multiple cultures.
    /// Domain: Culture, Entity: Culture
    /// </summary>
    public const string CultureSplit = "CultureSplit";

    /// <summary>
    /// Cultures merged.
    /// Domain: Culture, Entity: Culture
    /// </summary>
    public const string CultureMerge = "CultureMerge";

    /// <summary>
    /// A culture went extinct.
    /// Domain: Culture, Entity: Culture
    /// </summary>
    public const string CultureExtinction = "CultureExtinction";

    /// <summary>
    /// A cultural trait was adopted.
    /// Domain: Culture, Entity: Culture
    /// </summary>
    public const string TraitAdoption = "TraitAdoption";

    /// <summary>
    /// A cultural trait was lost.
    /// Domain: Culture, Entity: Culture
    /// </summary>
    public const string TraitLoss = "TraitLoss";

    /// <summary>
    /// A technology was discovered.
    /// Domain: Culture, Entity: Culture
    /// </summary>
    public const string TechnologyDiscovery = "TechnologyDiscovery";

    /// <summary>
    /// A technology spread between cultures.
    /// Domain: Culture, Entity: Culture
    /// </summary>
    public const string TechnologySpread = "TechnologySpread";

    /// <summary>
    /// A religion emerged.
    /// Domain: Culture, Entity: Culture
    /// </summary>
    public const string ReligionEmergence = "ReligionEmergence";

    /// <summary>
    /// A religious reform or schism occurred.
    /// Domain: Culture, Entity: Culture
    /// </summary>
    public const string ReligiousReform = "ReligiousReform";

    /// <summary>
    /// Trade route established.
    /// Domain: Culture, Entity: TradeRoute
    /// </summary>
    public const string TradeRouteEstablished = "TradeRouteEstablished";

    /// <summary>
    /// Cultural contact event (first meeting).
    /// Domain: Culture, Entity: Culture
    /// </summary>
    public const string CulturalContact = "CulturalContact";
}

/// <summary>
/// Event payload for culture emergence event.
/// </summary>
public record CultureEmergencePayload
{
    /// <summary>
    /// ID of the new culture.
    /// </summary>
    public required string CultureId { get; init; }

    /// <summary>
    /// Name of the culture.
    /// </summary>
    public required string CultureName { get; init; }

    /// <summary>
    /// ID of the parent culture if any.
    /// </summary>
    public string? ParentCultureId { get; init; }

    /// <summary>
    /// ID of the species that forms this culture.
    /// </summary>
    public required string SpeciesId { get; init; }

    /// <summary>
    /// Region where the culture emerged.
    /// </summary>
    public required string OriginRegionId { get; init; }

    /// <summary>
    /// Initial cultural traits.
    /// </summary>
    public IReadOnlyList<string>? InitialTraits { get; init; }
}

/// <summary>
/// Event payload for culture split event.
/// </summary>
public record CultureSplitPayload
{
    /// <summary>
    /// ID of the parent culture.
    /// </summary>
    public required string ParentCultureId { get; init; }

    /// <summary>
    /// IDs of the daughter cultures.
    /// </summary>
    public required IReadOnlyList<string> DaughterCultureIds { get; init; }

    /// <summary>
    /// Cause of the split (e.g., "migration", "religious_schism", "political_division").
    /// </summary>
    public string? Cause { get; init; }

    /// <summary>
    /// Traits that differentiate the daughter cultures.
    /// </summary>
    public IReadOnlyList<string>? DifferentiatingTraits { get; init; }
}

/// <summary>
/// Event payload for culture merge event.
/// </summary>
public record CultureMergePayload
{
    /// <summary>
    /// IDs of the cultures that merged.
    /// </summary>
    public required IReadOnlyList<string> SourceCultureIds { get; init; }

    /// <summary>
    /// ID of the resulting culture.
    /// </summary>
    public required string ResultCultureId { get; init; }

    /// <summary>
    /// Name of the resulting culture.
    /// </summary>
    public required string ResultCultureName { get; init; }

    /// <summary>
    /// Type of merge (e.g., "assimilation", "synthesis", "conquest").
    /// </summary>
    public string? MergeType { get; init; }
}

/// <summary>
/// Event payload for trait adoption event.
/// </summary>
public record TraitAdoptionPayload
{
    /// <summary>
    /// ID of the culture adopting the trait.
    /// </summary>
    public required string CultureId { get; init; }

    /// <summary>
    /// Name of the adopted trait.
    /// </summary>
    public required string TraitName { get; init; }

    /// <summary>
    /// Category of the trait (e.g., "technology", "social", "religious", "artistic").
    /// </summary>
    public required string TraitCategory { get; init; }

    /// <summary>
    /// ID of the source culture if borrowed.
    /// </summary>
    public string? SourceCultureId { get; init; }

    /// <summary>
    /// Whether this was an indigenous innovation.
    /// </summary>
    public bool IsIndigenous { get; init; }
}

/// <summary>
/// Event payload for technology discovery event.
/// </summary>
public record TechnologyDiscoveryPayload
{
    /// <summary>
    /// ID of the discovering culture.
    /// </summary>
    public required string CultureId { get; init; }

    /// <summary>
    /// Name of the technology.
    /// </summary>
    public required string TechnologyName { get; init; }

    /// <summary>
    /// Category of technology (e.g., "agriculture", "metallurgy", "writing", "navigation").
    /// </summary>
    public required string TechnologyCategory { get; init; }

    /// <summary>
    /// Prerequisites that enabled this discovery.
    /// </summary>
    public IReadOnlyList<string>? Prerequisites { get; init; }

    /// <summary>
    /// Impact description.
    /// </summary>
    public string? ImpactDescription { get; init; }
}

/// <summary>
/// Event payload for trade route established event.
/// </summary>
public record TradeRouteEstablishedPayload
{
    /// <summary>
    /// ID of the trade route.
    /// </summary>
    public required string TradeRouteId { get; init; }

    /// <summary>
    /// IDs of settlements connected by the route.
    /// </summary>
    public required IReadOnlyList<string> SettlementIds { get; init; }

    /// <summary>
    /// IDs of cultures participating in trade.
    /// </summary>
    public required IReadOnlyList<string> CultureIds { get; init; }

    /// <summary>
    /// Primary goods traded.
    /// </summary>
    public IReadOnlyList<string>? TradedGoods { get; init; }

    /// <summary>
    /// Length of the route in canonical length units.
    /// </summary>
    public double? RouteLength { get; init; }
}

/// <summary>
/// Event payload for cultural contact event.
/// </summary>
public record CulturalContactPayload
{
    /// <summary>
    /// IDs of the cultures that made contact.
    /// </summary>
    public required IReadOnlyList<string> CultureIds { get; init; }

    /// <summary>
    /// Region where contact occurred.
    /// </summary>
    public required string ContactRegionId { get; init; }

    /// <summary>
    /// Nature of the contact (e.g., "peaceful", "hostile", "trade").
    /// </summary>
    public required string ContactNature { get; init; }

    /// <summary>
    /// Whether this led to ongoing interaction.
    /// </summary>
    public bool OngoingInteraction { get; init; }
}
