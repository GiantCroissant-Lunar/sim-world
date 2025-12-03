using SimWorld.Abstractions.Time;

namespace SimWorld.Abstractions.Culture;

/// <summary>
/// Status of a culture in the simulation.
/// </summary>
public enum CultureStatus
{
    /// <summary>
    /// Culture is active with living members.
    /// </summary>
    Active,

    /// <summary>
    /// Culture is declining but still has members.
    /// </summary>
    Declining,

    /// <summary>
    /// Culture has been absorbed into another culture.
    /// </summary>
    Absorbed,

    /// <summary>
    /// Culture is extinct with no living members.
    /// </summary>
    Extinct
}

/// <summary>
/// Represents a culture in the world.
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
    /// ID of the primary language spoken by this culture.
    /// </summary>
    public required string PrimaryLanguageId { get; init; }

    /// <summary>
    /// IDs of regions where this culture is present.
    /// </summary>
    public IReadOnlyList<string> RegionIds { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Tick when this culture emerged.
    /// </summary>
    public required CanonicalTick EmergenceTick { get; init; }

    /// <summary>
    /// Current status of the culture.
    /// </summary>
    public required CultureStatus Status { get; init; }

    /// <summary>
    /// Cultural traits adopted by this culture.
    /// </summary>
    public IReadOnlyList<string> Traits { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Total population belonging to this culture.
    /// </summary>
    public long Population { get; init; }

    /// <summary>
    /// IDs of child cultures that split from this one.
    /// </summary>
    public IReadOnlyList<string> ChildCultureIds { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Tick when the culture went extinct (if applicable).
    /// </summary>
    public CanonicalTick? ExtinctTick { get; init; }

    /// <summary>
    /// ID of the culture this was absorbed into (if applicable).
    /// </summary>
    public string? AbsorbedIntoCultureId { get; init; }

    /// <summary>
    /// Schema version for migration support.
    /// </summary>
    public int SchemaVersion { get; init; } = 1;
}
