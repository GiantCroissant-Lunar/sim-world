namespace SimWorld.Political.Events;

/// <summary>
/// Political domain event type constants.
/// Defines all domain-specific event types for the Political domain per RFC-022 domain-sliced organization.
/// </summary>
public static class PoliticalEventTypes
{
    /// <summary>
    /// A new state has been formed.
    /// Domain: Political, Entity: State
    /// </summary>
    public const string StateFormed = "StateFormed";

    /// <summary>
    /// A state was dissolved.
    /// Domain: Political, Entity: State
    /// </summary>
    public const string StateDissolved = "StateDissolved";

    /// <summary>
    /// States merged into one.
    /// Domain: Political, Entity: State
    /// </summary>
    public const string StateMerge = "StateMerge";

    /// <summary>
    /// A state split into multiple states.
    /// Domain: Political, Entity: State
    /// </summary>
    public const string StateSplit = "StateSplit";

    /// <summary>
    /// Border changed between states.
    /// Domain: Political, Entity: StateBorder
    /// </summary>
    public const string BorderChange = "BorderChange";

    /// <summary>
    /// War declared between states.
    /// Domain: Political, Entity: War
    /// </summary>
    public const string WarDeclared = "WarDeclared";

    /// <summary>
    /// War ended (peace treaty, surrender, etc.).
    /// Domain: Political, Entity: War
    /// </summary>
    public const string WarEnded = "WarEnded";

    /// <summary>
    /// Battle occurred.
    /// Domain: Political, Entity: Battle
    /// </summary>
    public const string BattleOccurred = "BattleOccurred";

    /// <summary>
    /// Treaty signed between states.
    /// Domain: Political, Entity: Treaty
    /// </summary>
    public const string TreatySigned = "TreatySigned";

    /// <summary>
    /// Alliance formed.
    /// Domain: Political, Entity: Alliance
    /// </summary>
    public const string AllianceFormed = "AllianceFormed";

    /// <summary>
    /// Alliance dissolved.
    /// Domain: Political, Entity: Alliance
    /// </summary>
    public const string AllianceDissolved = "AllianceDissolved";

    /// <summary>
    /// Ruler changed (succession, election, coup).
    /// Domain: Political, Entity: State
    /// </summary>
    public const string RulerChanged = "RulerChanged";

    /// <summary>
    /// Government type changed.
    /// Domain: Political, Entity: State
    /// </summary>
    public const string GovernmentChanged = "GovernmentChanged";

    /// <summary>
    /// Diplomatic relations established.
    /// Domain: Political, Entity: State
    /// </summary>
    public const string DiplomaticRelationsEstablished = "DiplomaticRelationsEstablished";

    /// <summary>
    /// Rebellion or revolt occurred.
    /// Domain: Political, Entity: State
    /// </summary>
    public const string Rebellion = "Rebellion";

    /// <summary>
    /// Territory annexed.
    /// Domain: Political, Entity: State
    /// </summary>
    public const string TerritoryAnnexed = "TerritoryAnnexed";

    /// <summary>
    /// Independence declared.
    /// Domain: Political, Entity: State
    /// </summary>
    public const string IndependenceDeclared = "IndependenceDeclared";
}

/// <summary>
/// Event payload for state formed event.
/// </summary>
public record StateFormedPayload
{
    /// <summary>
    /// ID of the new state.
    /// </summary>
    public required string StateId { get; init; }

    /// <summary>
    /// Name of the state.
    /// </summary>
    public required string StateName { get; init; }

    /// <summary>
    /// Type of government (e.g., "Monarchy", "Republic", "Theocracy").
    /// </summary>
    public required string GovernmentType { get; init; }

    /// <summary>
    /// ID of the founding culture.
    /// </summary>
    public required string FoundingCultureId { get; init; }

    /// <summary>
    /// ID of the capital settlement.
    /// </summary>
    public string? CapitalSettlementId { get; init; }

    /// <summary>
    /// IDs of initial regions controlled.
    /// </summary>
    public required IReadOnlyList<string> InitialRegionIds { get; init; }
}

/// <summary>
/// Event payload for state dissolved event.
/// </summary>
public record StateDissolvedPayload
{
    /// <summary>
    /// ID of the dissolved state.
    /// </summary>
    public required string StateId { get; init; }

    /// <summary>
    /// Cause of dissolution (e.g., "conquest", "collapse", "voluntary").
    /// </summary>
    public required string Cause { get; init; }

    /// <summary>
    /// Successor state IDs if any.
    /// </summary>
    public IReadOnlyList<string>? SuccessorStateIds { get; init; }
}

/// <summary>
/// Event payload for state merge event.
/// </summary>
public record StateMergePayload
{
    /// <summary>
    /// IDs of states that merged.
    /// </summary>
    public required IReadOnlyList<string> SourceStateIds { get; init; }

    /// <summary>
    /// ID of the resulting state.
    /// </summary>
    public required string ResultStateId { get; init; }

    /// <summary>
    /// Name of the resulting state.
    /// </summary>
    public required string ResultStateName { get; init; }

    /// <summary>
    /// Type of merge (e.g., "union", "conquest", "federation").
    /// </summary>
    public required string MergeType { get; init; }
}

/// <summary>
/// Event payload for war declared event.
/// </summary>
public record WarDeclaredPayload
{
    /// <summary>
    /// ID of the war.
    /// </summary>
    public required string WarId { get; init; }

    /// <summary>
    /// Name of the war.
    /// </summary>
    public string? WarName { get; init; }

    /// <summary>
    /// IDs of the aggressor states.
    /// </summary>
    public required IReadOnlyList<string> AggressorStateIds { get; init; }

    /// <summary>
    /// IDs of the defender states.
    /// </summary>
    public required IReadOnlyList<string> DefenderStateIds { get; init; }

    /// <summary>
    /// Casus belli (cause of war).
    /// </summary>
    public required string CasusBelli { get; init; }
}

/// <summary>
/// Event payload for war ended event.
/// </summary>
public record WarEndedPayload
{
    /// <summary>
    /// ID of the war.
    /// </summary>
    public required string WarId { get; init; }

    /// <summary>
    /// How the war ended (e.g., "treaty", "surrender", "white_peace", "annihilation").
    /// </summary>
    public required string EndType { get; init; }

    /// <summary>
    /// IDs of victorious states.
    /// </summary>
    public IReadOnlyList<string>? VictorStateIds { get; init; }

    /// <summary>
    /// Duration of the war in ticks.
    /// </summary>
    public long? DurationTicks { get; init; }

    /// <summary>
    /// ID of the peace treaty if applicable.
    /// </summary>
    public string? TreatyId { get; init; }
}

/// <summary>
/// Event payload for battle occurred event.
/// </summary>
public record BattleOccurredPayload
{
    /// <summary>
    /// ID of the battle.
    /// </summary>
    public required string BattleId { get; init; }

    /// <summary>
    /// ID of the war this battle is part of.
    /// </summary>
    public required string WarId { get; init; }

    /// <summary>
    /// Region where the battle occurred.
    /// </summary>
    public required string RegionId { get; init; }

    /// <summary>
    /// IDs of participating states on side A.
    /// </summary>
    public required IReadOnlyList<string> SideAStateIds { get; init; }

    /// <summary>
    /// IDs of participating states on side B.
    /// </summary>
    public required IReadOnlyList<string> SideBStateIds { get; init; }

    /// <summary>
    /// Winner side ("A", "B", or "Draw").
    /// </summary>
    public required string Victor { get; init; }

    /// <summary>
    /// Casualties on side A.
    /// </summary>
    public long? SideACasualties { get; init; }

    /// <summary>
    /// Casualties on side B.
    /// </summary>
    public long? SideBCasualties { get; init; }
}

/// <summary>
/// Event payload for treaty signed event.
/// </summary>
public record TreatySignedPayload
{
    /// <summary>
    /// ID of the treaty.
    /// </summary>
    public required string TreatyId { get; init; }

    /// <summary>
    /// Name of the treaty.
    /// </summary>
    public string? TreatyName { get; init; }

    /// <summary>
    /// IDs of signatory states.
    /// </summary>
    public required IReadOnlyList<string> SignatoryStateIds { get; init; }

    /// <summary>
    /// Type of treaty (e.g., "peace", "trade", "alliance", "non_aggression").
    /// </summary>
    public required string TreatyType { get; init; }

    /// <summary>
    /// Key terms of the treaty.
    /// </summary>
    public IReadOnlyList<string>? Terms { get; init; }
}

/// <summary>
/// Event payload for ruler changed event.
/// </summary>
public record RulerChangedPayload
{
    /// <summary>
    /// ID of the state.
    /// </summary>
    public required string StateId { get; init; }

    /// <summary>
    /// ID of the previous ruler (if any).
    /// </summary>
    public string? PreviousRulerId { get; init; }

    /// <summary>
    /// ID of the new ruler.
    /// </summary>
    public required string NewRulerId { get; init; }

    /// <summary>
    /// Name of the new ruler.
    /// </summary>
    public required string NewRulerName { get; init; }

    /// <summary>
    /// How the succession happened (e.g., "death", "abdication", "election", "coup").
    /// </summary>
    public required string SuccessionType { get; init; }
}

/// <summary>
/// Event payload for territory annexed event.
/// </summary>
public record TerritoryAnnexedPayload
{
    /// <summary>
    /// ID of the annexing state.
    /// </summary>
    public required string AnnexingStateId { get; init; }

    /// <summary>
    /// ID of the state losing territory (if any).
    /// </summary>
    public string? LosingStateId { get; init; }

    /// <summary>
    /// IDs of annexed regions.
    /// </summary>
    public required IReadOnlyList<string> AnnexedRegionIds { get; init; }

    /// <summary>
    /// Method of annexation (e.g., "conquest", "purchase", "treaty", "colonization").
    /// </summary>
    public required string AnnexationMethod { get; init; }
}

/// <summary>
/// Event payload for independence declared event.
/// </summary>
public record IndependenceDeclaredPayload
{
    /// <summary>
    /// ID of the new independent state.
    /// </summary>
    public required string NewStateId { get; init; }

    /// <summary>
    /// Name of the new state.
    /// </summary>
    public required string NewStateName { get; init; }

    /// <summary>
    /// ID of the former ruling state.
    /// </summary>
    public required string FormerRulerStateId { get; init; }

    /// <summary>
    /// Whether independence was recognized.
    /// </summary>
    public bool RecognizedByFormerRuler { get; init; }

    /// <summary>
    /// Regions claimed by the new state.
    /// </summary>
    public required IReadOnlyList<string> ClaimedRegionIds { get; init; }
}
