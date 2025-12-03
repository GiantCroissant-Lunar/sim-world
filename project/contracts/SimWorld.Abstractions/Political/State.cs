using SimWorld.Abstractions.Time;

namespace SimWorld.Abstractions.Political;

/// <summary>
/// Types of government systems.
/// </summary>
public enum GovernmentType
{
    /// <summary>
    /// Tribal organization led by elders or chiefs.
    /// </summary>
    Tribal,

    /// <summary>
    /// Monarchical rule with hereditary succession.
    /// </summary>
    Monarchy,

    /// <summary>
    /// Rule by elected officials.
    /// </summary>
    Republic,

    /// <summary>
    /// Rule by a small group of elites.
    /// </summary>
    Oligarchy,

    /// <summary>
    /// Rule by a single leader with absolute power.
    /// </summary>
    Dictatorship,

    /// <summary>
    /// Rule by religious authorities.
    /// </summary>
    Theocracy,

    /// <summary>
    /// Military-led government.
    /// </summary>
    Military,

    /// <summary>
    /// Federation of semi-autonomous regions.
    /// </summary>
    Federation,

    /// <summary>
    /// Union of multiple states under common government.
    /// </summary>
    Confederation,

    /// <summary>
    /// Colonial administration by foreign power.
    /// </summary>
    Colony
}

/// <summary>
/// Methods of determining succession.
/// </summary>
public enum SuccessionType
{
    /// <summary>
    /// Inheritance through bloodline.
    /// </summary>
    Hereditary,

    /// <summary>
    /// Selection by vote or council.
    /// </summary>
    Elective,

    /// <summary>
    /// Selection by religious authorities.
    /// </summary>
    Theocratic,

    /// <summary>
    /// Determined by military strength.
    /// </summary>
    Conquest,

    /// <summary>
    /// Selection based on merit or achievement.
    /// </summary>
    Meritocratic,

    /// <summary>
    /// Rotation among eligible candidates.
    /// </summary>
    Rotating,

    /// <summary>
    /// Claimed to be divinely appointed.
    /// </summary>
    DivineRight
}

/// <summary>
/// Military strategic approaches.
/// </summary>
public enum MilitaryDoctrine
{
    /// <summary>
    /// Focus on protecting existing territory.
    /// </summary>
    Defensive,

    /// <summary>
    /// Focus on rapid expansion.
    /// </summary>
    Offensive,

    /// <summary>
    /// Balance of defense and offense.
    /// </summary>
    Balanced,

    /// <summary>
    /// Focus on mobile warfare.
    /// </summary>
    Mobile,

    /// <summary>
    /// Focus on siege and fortification.
    /// </summary>
    Siege,

    /// <summary>
    /// Focus on naval power.
    /// </summary>
    Naval,

    /// <summary>
    /// Focus on guerrilla tactics.
    /// </summary>
    Guerrilla,

    /// <summary>
    /// Focus on trade and economic warfare.
    /// </summary>
    Mercantile
}

/// <summary>
/// Represents a political state in the world.
/// </summary>
public sealed record State
{
    /// <summary>
    /// Unique identifier for the state.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Name of the state.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Type of government system.
    /// </summary>
    public required GovernmentType GovernmentType { get; init; }

    /// <summary>
    /// Method of succession.
    /// </summary>
    public required SuccessionType SuccessionType { get; init; }

    /// <summary>
    /// Military strategic doctrine.
    /// </summary>
    public required MilitaryDoctrine MilitaryDoctrine { get; init; }

    /// <summary>
    /// ID of the dominant culture.
    /// </summary>
    public required string DominantCultureId { get; init; }

    /// <summary>
    /// ID of the capital settlement.
    /// </summary>
    public required string CapitalId { get; init; }

    /// <summary>
    /// IDs of controlled regions.
    /// </summary>
    public IReadOnlyList<string> ControlledRegionIds { get; init; } = Array.Empty<string>();

    /// <summary>
    /// IDs of allied states.
    /// </summary>
    public IReadOnlyList<string> AlliedStateIds { get; init; } = Array.Empty<string>();

    /// <summary>
    /// IDs of states at war with this state.
    /// </summary>
    public IReadOnlyList<string> AtWarWithStateIds { get; init; } = Array.Empty<string>();

    /// <summary>
    /// IDs of vassal states.
    /// </summary>
    public IReadOnlyList<string> VassalStateIds { get; init; } = Array.Empty<string>();

    /// <summary>
    /// ID of suzerain state (if vassal).
    /// </summary>
    public string? SuzerainStateId { get; init; }

    /// <summary>
    /// Political stability (0.0 to 1.0).
    /// </summary>
    public required double Stability { get; init; }

    /// <summary>
    /// Legitimacy of current government (0.0 to 1.0).
    /// </summary>
    public required double Legitimacy { get; init; }

    /// <summary>
    /// Tick when state was founded.
    /// </summary>
    public required long FoundedTick { get; init; }

    /// <summary>
    /// Tick when state ended (if applicable).
    /// </summary>
    public long? EndTick { get; init; }

    /// <summary>
    /// ID of current ruler.
    /// </summary>
    public string? CurrentRulerId { get; init; }

    /// <summary>
    /// ID of ruling dynasty.
    /// </summary>
    public string? DynastyId { get; init; }

    /// <summary>
    /// Additional notes about the state.
    /// </summary>
    public string? Notes { get; init; }

    /// <summary>
    /// Schema version for migration support.
    /// </summary>
    public int SchemaVersion { get; init; } = 1;
}
