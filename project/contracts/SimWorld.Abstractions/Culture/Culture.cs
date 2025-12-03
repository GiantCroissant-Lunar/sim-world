using SimWorld.Abstractions.Time;

namespace SimWorld.Abstractions.Culture;

/// <summary>
/// Technology levels for cultures.
/// </summary>
public enum TechLevel
{
    /// <summary>
    /// Stone tools and basic survival.
    /// </summary>
    StoneAge,

    /// <summary>
    /// Metalworking and agriculture.
    /// </summary>
    BronzeAge,

    /// <summary>
    /// Iron tools and organized warfare.
    /// </summary>
    IronAge,

    /// <summary>
    /// Early mechanical innovations.
    /// </summary>
    Classical,

    /// <summary>
    /// Advanced engineering and philosophy.
    /// </summary>
    Medieval,

    /// <summary>
    /// Gunpowder and exploration.
    /// </summary>
    Renaissance,

    /// <summary>
    /// Industrial manufacturing.
    /// </summary>
    Industrial,

    /// <summary>
    /// Mass production and global trade.
    /// </summary>
    Modern,

    /// <summary>
    /// Digital technology and space.
    /// </summary>
    Information,

    /// <summary>
    /// Advanced beyond current comprehension.
    /// </summary>
    Future
}

/// <summary>
/// Represents a cultural trait.
/// </summary>
public sealed record CulturalTrait
{
    /// <summary>
    /// Unique identifier for the trait.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Name of the trait.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Category of trait (e.g., social, religious, martial).
    /// </summary>
    public required string Category { get; init; }

    /// <summary>
    /// Strength of the trait (0.0 to 1.0).
    /// </summary>
    public required double Strength { get; init; }

    /// <summary>
    /// Description of what the trait represents.
    /// </summary>
    public string? Description { get; init; }
}

/// <summary>
/// Represents a culture in world.
/// </summary>
public sealed record Culture
{
    /// <summary>
    /// Unique identifier for the culture.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Name of the culture.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// ID of the parent culture this split from (null for root cultures).
    /// </summary>
    public string? ParentCultureId { get; init; }

    /// <summary>
    /// Tick when this culture branched from parent.
    /// </summary>
    public required long BranchTick { get; init; }

    /// <summary>
    /// ID of the primary language spoken by this culture.
    /// </summary>
    public required string LanguageId { get; init; }

    /// <summary>
    /// ID of the primary region where culture originated.
    /// </summary>
    public required string PrimaryRegionId { get; init; }

    /// <summary>
    /// IDs of regions where this culture is present.
    /// </summary>
    public IReadOnlyList<string> PresentRegionIds { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Cultural traits adopted by this culture.
    /// </summary>
    public IReadOnlyList<CulturalTrait> Traits { get; init; } = Array.Empty<CulturalTrait>();

    /// <summary>
    /// Cultural values and their strengths (0.0 to 1.0).
    /// </summary>
    public IReadOnlyDictionary<string, double> Values { get; init; } = new Dictionary<string, double>();

    /// <summary>
    /// Technology level of the culture.
    /// </summary>
    public required TechLevel TechLevel { get; init; }

    /// <summary>
    /// Cultural stability (0.0 to 1.0).
    /// </summary>
    public required double Stability { get; init; }

    /// <summary>
    /// Cultural legitimacy (0.0 to 1.0).
    /// </summary>
    public required double Legitimacy { get; init; }

    /// <summary>
    /// Tick when culture was founded.
    /// </summary>
    public required long FoundedTick { get; init; }

    /// <summary>
    /// Tick when culture ended (if applicable).
    /// </summary>
    public long? EndTick { get; init; }

    /// <summary>
    /// Additional notes about the culture.
    /// </summary>
    public string? Notes { get; init; }

    /// <summary>
    /// Schema version for migration support.
    /// </summary>
    public int SchemaVersion { get; init; } = 1;
}
