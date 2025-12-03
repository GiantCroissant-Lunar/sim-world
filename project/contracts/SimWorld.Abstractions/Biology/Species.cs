using SimWorld.Abstractions.Time;
using SimWorld.Abstractions.Space;

namespace SimWorld.Abstractions.Biology;

/// <summary>
/// Represents a species in the world with both primordial and cultural naming.
/// </summary>
public record Species
{
    /// <summary>
    /// Unique identifier for the species.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Tick when this species emerged.
    /// </summary>
    public required CanonicalTick EmergenceTick { get; init; }

    /// <summary>
    /// Primordial "true name" for this species.
    /// Generated before any culture exists.
    /// Example: "Eldar" (Star-people).
    /// </summary>
    public required string PrimordialName { get; init; }

    /// <summary>
    /// Cultural names for this species.
    /// Key = cultureId, Value = local name.
    /// Example: { "culture_elvish": "Eldar", "culture_human": "Elves" }
    /// </summary>
    public Dictionary<string, string> CulturalNames { get; init; } = new();

    /// <summary>
    /// Scientific classification of the species.
    /// </summary>
    public SpeciesClassification Classification { get; init; } = new();

    /// <summary>
    /// Physical characteristics of the species.
    /// </summary>
    public SpeciesCharacteristics Characteristics { get; init; } = new();

    /// <summary>
    /// Behavioral traits of the species.
    /// </summary>
    public SpeciesBehavior Behavior { get; init; } = new();

    /// <summary>
    /// Habitat preferences of the species.
    /// </summary>
    public List<string> PreferredHabitats { get; init; } = new();

    /// <summary>
    /// Whether this species is intelligent/capable of culture.
    /// </summary>
    public bool IsIntelligent { get; init; } = false;

    /// <summary>
    /// Optional semantic meaning of primordial name.
    /// </summary>
    public string? Meaning { get; init; }
}

/// <summary>
/// Scientific classification of a species.
/// </summary>
public record SpeciesClassification
{
    public string? Kingdom { get; init; }
    public string? Phylum { get; init; }
    public string? Class { get; init; }
    public string? Order { get; init; }
    public string? Family { get; init; }
    public string? Genus { get; init; }
    public string? Species { get; init; }
}

/// <summary>
/// Physical characteristics of a species.
/// </summary>
public record SpeciesCharacteristics
{
    /// <summary>
    /// Average height in canonical units.
    /// </summary>
    public double? AverageHeight { get; init; }

    /// <summary>
    /// Average weight in canonical units.
    /// </summary>
    public double? AverageWeight { get; init; }

    /// <summary>
    /// Average lifespan in ticks.
    /// </summary>
    public CanonicalTick? AverageLifespan { get; init; }

    /// <summary>
    /// Whether the species is warm-blooded.
    /// </summary>
    public bool? IsWarmBlooded { get; init; }

    /// <summary>
    /// Method of reproduction.
    /// </summary>
    public ReproductionMethod Reproduction { get; init; } = ReproductionMethod.Sexual;

    /// <summary>
    /// Diet type of the species.
    /// </summary>
    public DietType Diet { get; init; } = DietType.Omnivore;
}

/// <summary>
/// Behavioral traits of a species.
/// </summary>
public record SpeciesBehavior
{
    /// <summary>
    /// Social structure of the species.
    /// </summary>
    public SocialStructure SocialStructure { get; init; } = SocialStructure.Solitary;

    /// <summary>
    /// Whether the species is territorial.
    /// </summary>
    public bool IsTerritorial { get; init; } = false;

    /// <summary>
    /// Whether the species is migratory.
    /// </summary>
    public bool IsMigratory { get; init; } = false;

    /// <summary>
    /// Whether the species is nocturnal.
    /// </summary>
    public bool IsNocturnal { get; init; } = false;

    /// <summary>
    /// Intelligence level of the species.
    /// </summary>
    public IntelligenceLevel Intelligence { get; init; } = IntelligenceLevel.Animal;
}

/// <summary>
/// Reproduction methods for species.
/// </summary>
public enum ReproductionMethod
{
    Sexual,
    Asexual,
    Budding,
    Spores,
    Parthenogenesis
}

/// <summary>
/// Diet types for species.
/// </summary>
public enum DietType
{
    Carnivore,
    Herbivore,
    Omnivore,
    Insectivore,
    Piscivore,
    Nectarivore,
    Frugivore
}

/// <summary>
/// Social structures for species.
/// </summary>
public enum SocialStructure
{
    Solitary,
    PairBonded,
    SmallGroup,
    LargeGroup,
    Herd,
    Pack,
    Flock,
    Hive,
    Complex
}

/// <summary>
/// Intelligence levels for species.
/// </summary>
public enum IntelligenceLevel
{
    Plant,
    Animal,
    SemiIntelligent,
    Intelligent,
    HighlyIntelligent,
    Transcendent
}
