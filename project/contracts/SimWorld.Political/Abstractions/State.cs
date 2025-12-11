namespace SimWorld.Political;

/// <summary>
/// Types of government systems.
/// </summary>
public enum GovernmentType
{
    Tribal,
    Monarchy,
    Republic,
    Oligarchy,
    Dictatorship,
    Theocracy,
    Military,
    Federation,
    Confederation,
    Colony
}

/// <summary>
/// Methods of determining succession.
/// </summary>
public enum SuccessionType
{
    Hereditary,
    Elective,
    Theocratic,
    Conquest,
    Meritocratic,
    Rotating,
    DivineRight
}

/// <summary>
/// Military strategic approaches.
/// </summary>
public enum MilitaryDoctrine
{
    Defensive,
    Offensive,
    Balanced,
    Mobile,
    Siege,
    Naval,
    Guerrilla,
    Mercantile
}

/// <summary>
/// Represents a political state in the world.
/// </summary>
public sealed record State
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required GovernmentType GovernmentType { get; init; }
    public required SuccessionType SuccessionType { get; init; }
    public required MilitaryDoctrine MilitaryDoctrine { get; init; }
    public required string DominantCultureId { get; init; }
    public required string CapitalId { get; init; }
    public IReadOnlyList<string> ControlledRegionIds { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> AlliedStateIds { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> AtWarWithStateIds { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> VassalStateIds { get; init; } = Array.Empty<string>();
    public string? SuzerainStateId { get; init; }
    public required double Stability { get; init; }
    public required double Legitimacy { get; init; }
    public required long FoundedTick { get; init; }
    public long? EndTick { get; init; }
    public string? CurrentRulerId { get; init; }
    public string? DynastyId { get; init; }
    public string? Notes { get; init; }
    public int SchemaVersion { get; init; } = 1;
}
