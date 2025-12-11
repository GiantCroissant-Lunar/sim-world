namespace SimWorld.Species.Events;

/// <summary>
/// Species domain event type constants.
/// Defines all domain-specific event types for the Species domain per RFC-022 domain-sliced organization.
/// </summary>
public static class SpeciesEventTypes
{
    /// <summary>
    /// A new species emerges in the world.
    /// Domain: Species, Entity: Species
    /// </summary>
    public const string SpeciesEmergence = "SpeciesEmergence";

    /// <summary>
    /// A species undergoes speciation (splits into new species).
    /// Domain: Species, Entity: Species
    /// </summary>
    public const string Speciation = "Speciation";

    /// <summary>
    /// A species goes extinct.
    /// Domain: Species, Entity: Species
    /// </summary>
    public const string Extinction = "Extinction";

    /// <summary>
    /// A species undergoes mutation.
    /// Domain: Species, Entity: Species
    /// </summary>
    public const string Mutation = "Mutation";

    /// <summary>
    /// A species migrates to a new region.
    /// Domain: Species, Entity: Species
    /// </summary>
    public const string Migration = "Migration";

    /// <summary>
    /// A species population changes significantly.
    /// Domain: Species, Entity: Species
    /// </summary>
    public const string PopulationChange = "PopulationChange";

    /// <summary>
    /// A species adapts to a new environment.
    /// Domain: Species, Entity: Species
    /// </summary>
    public const string Adaptation = "Adaptation";

    /// <summary>
    /// A species domesticated by a culture.
    /// Domain: Species, Entity: Species
    /// </summary>
    public const string Domestication = "Domestication";
}

/// <summary>
/// Event payload for species emergence event.
/// </summary>
public record SpeciesEmergencePayload
{
    /// <summary>
    /// Type of species that emerged (e.g., "Mammal", "Reptile", "Plant").
    /// </summary>
    public required string SpeciesType { get; init; }

    /// <summary>
    /// Primordial "true name" for this species.
    /// </summary>
    public required string PrimordialName { get; init; }

    /// <summary>
    /// Semantic meaning of the primordial name.
    /// </summary>
    public required string Meaning { get; init; }

    /// <summary>
    /// Whether this species is intelligent/capable of culture.
    /// </summary>
    public required bool IsIntelligent { get; init; }

    /// <summary>
    /// Habitat preferences of the species.
    /// </summary>
    public IReadOnlyList<string>? PreferredHabitats { get; init; }

    /// <summary>
    /// Initial region where the species emerged.
    /// </summary>
    public string? OriginRegionId { get; init; }
}

/// <summary>
/// Event payload for speciation event.
/// </summary>
public record SpeciationPayload
{
    /// <summary>
    /// ID of the parent species.
    /// </summary>
    public required string ParentSpeciesId { get; init; }

    /// <summary>
    /// ID of the new species created by speciation.
    /// </summary>
    public required string NewSpeciesId { get; init; }

    /// <summary>
    /// Type of speciation (e.g., "allopatric", "sympatric", "parapatric").
    /// </summary>
    public required string SpeciationType { get; init; }

    /// <summary>
    /// Key trait differences from parent species.
    /// </summary>
    public IReadOnlyList<string>? TraitDifferences { get; init; }

    /// <summary>
    /// Region where speciation occurred.
    /// </summary>
    public string? SpeciationRegionId { get; init; }
}

/// <summary>
/// Event payload for extinction event.
/// </summary>
public record ExtinctionPayload
{
    /// <summary>
    /// ID of the extinct species.
    /// </summary>
    public required string SpeciesId { get; init; }

    /// <summary>
    /// Cause of extinction (e.g., "climate_change", "competition", "predation", "catastrophe").
    /// </summary>
    public required string Cause { get; init; }

    /// <summary>
    /// Final population count before extinction.
    /// </summary>
    public long? FinalPopulation { get; init; }

    /// <summary>
    /// Regions where the species was last present.
    /// </summary>
    public IReadOnlyList<string>? LastRegionIds { get; init; }

    /// <summary>
    /// Whether this was a mass extinction event.
    /// </summary>
    public bool IsMassExtinction { get; init; }
}

/// <summary>
/// Event payload for mutation event.
/// </summary>
public record MutationPayload
{
    /// <summary>
    /// ID of the species that mutated.
    /// </summary>
    public required string SpeciesId { get; init; }

    /// <summary>
    /// Type of mutation (e.g., "beneficial", "neutral", "deleterious").
    /// </summary>
    public required string MutationType { get; init; }

    /// <summary>
    /// Traits affected by the mutation.
    /// </summary>
    public required IReadOnlyList<string> AffectedTraits { get; init; }

    /// <summary>
    /// Whether the mutation spread through the population.
    /// </summary>
    public bool MutationFixed { get; init; }
}

/// <summary>
/// Event payload for migration event.
/// </summary>
public record MigrationPayload
{
    /// <summary>
    /// ID of the migrating species.
    /// </summary>
    public required string SpeciesId { get; init; }

    /// <summary>
    /// ID of the origin region.
    /// </summary>
    public required string OriginRegionId { get; init; }

    /// <summary>
    /// ID of the destination region.
    /// </summary>
    public required string DestinationRegionId { get; init; }

    /// <summary>
    /// Number of individuals that migrated.
    /// </summary>
    public long? PopulationMigrated { get; init; }

    /// <summary>
    /// Reason for migration (e.g., "food_scarcity", "climate_change", "predator_pressure").
    /// </summary>
    public string? MigrationReason { get; init; }
}

/// <summary>
/// Event payload for population change event.
/// </summary>
public record PopulationChangePayload
{
    /// <summary>
    /// ID of the species.
    /// </summary>
    public required string SpeciesId { get; init; }

    /// <summary>
    /// ID of the region.
    /// </summary>
    public required string RegionId { get; init; }

    /// <summary>
    /// Previous population count.
    /// </summary>
    public required long PreviousPopulation { get; init; }

    /// <summary>
    /// New population count.
    /// </summary>
    public required long NewPopulation { get; init; }

    /// <summary>
    /// Cause of population change.
    /// </summary>
    public string? Cause { get; init; }
}

/// <summary>
/// Event payload for adaptation event.
/// </summary>
public record AdaptationPayload
{
    /// <summary>
    /// ID of the adapting species.
    /// </summary>
    public required string SpeciesId { get; init; }

    /// <summary>
    /// Environment the species adapted to.
    /// </summary>
    public required string Environment { get; init; }

    /// <summary>
    /// Traits that developed or changed.
    /// </summary>
    public required IReadOnlyList<string> AdaptedTraits { get; init; }

    /// <summary>
    /// Time in ticks for adaptation to complete.
    /// </summary>
    public long? AdaptationDuration { get; init; }
}

/// <summary>
/// Event payload for domestication event.
/// </summary>
public record DomesticationPayload
{
    /// <summary>
    /// ID of the domesticated species.
    /// </summary>
    public required string SpeciesId { get; init; }

    /// <summary>
    /// ID of the culture that domesticated the species.
    /// </summary>
    public required string CultureId { get; init; }

    /// <summary>
    /// Purpose of domestication (e.g., "food", "labor", "companionship", "transport").
    /// </summary>
    public required string Purpose { get; init; }

    /// <summary>
    /// Region where domestication occurred.
    /// </summary>
    public string? DomesticationRegionId { get; init; }
}
