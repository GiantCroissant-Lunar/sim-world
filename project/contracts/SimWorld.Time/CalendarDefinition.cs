using System;
using System.Collections.Generic;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Time;

/// <summary>
/// JSON-driven calendar definition supporting complex calendar systems.
/// </summary>
public record CalendarDefinition
{
    /// <summary>
    /// Unique identifier for the calendar.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Human-readable name of the calendar.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// The culture that created this calendar, if applicable.
    /// </summary>
    public string? CultureId { get; init; }

    /// <summary>
    /// The tick when this calendar starts being valid.
    /// </summary>
    public required CanonicalTick OriginTick { get; init; }

    /// <summary>
    /// Named eras with start ticks. Eras can reset year counting.
    /// </summary>
    public required List<CalendarEra> Eras { get; init; } = new();

    /// <summary>
    /// Cyclical periods (e.g., Mayan b'ak'tun, Chinese 60-year cycle).
    /// </summary>
    public List<CalendarCycle>? Cycles { get; init; }

    /// <summary>
    /// Leap rules for intercalation.
    /// </summary>
    public LeapRules? LeapRules { get; init; }

    /// <summary>
    /// How years overflow at era boundaries.
    /// </summary>
    public EraOverflowBehavior OverflowBehavior { get; init; } = EraOverflowBehavior.ContinueCounting;
}

/// <summary>
/// Represents a calendar era.
/// </summary>
/// <param name="Name">The name of the era (e.g., "First Age", "Era of the Sun").</param>
/// <param name="StartTick">When the era begins in canonical ticks.</param>
/// <param name="ResetsYearCount">Whether year counting resets to 1 at era start.</param>
public record CalendarEra(
    string Name,
    CanonicalTick StartTick,
    bool ResetsYearCount
);

/// <summary>
/// Represents a cyclical period in a calendar.
/// </summary>
/// <param name="Name">Name of the cycle (e.g., "Katun", "Cycle").</param>
/// <param name="Length">Length in base units (years, days).</param>
/// <param name="Unit">Unit type ("years", "days").</param>
/// <param name="NestedIn">Whether this cycle is part of a larger cycle hierarchy.</param>
public record CalendarCycle(
    string Name,
    int Length,
    string Unit,
    bool NestedIn
);

/// <summary>
/// Leap year rules for a calendar.
/// </summary>
/// <param name="BaseYearLength">Days in a normal year.</param>
/// <param name="Rules">List of leap year rules.</param>
public record LeapRules(
    int BaseYearLength,
    List<LeapRule> Rules
);

/// <summary>
/// A single leap year rule.
/// </summary>
/// <param name="Frequency">Every N years.</param>
/// <param name="Offset">Starting from year M.</param>
/// <param name="DaysAdded">How many days to add.</param>
/// <param name="Exception">Exception rule (e.g., "except centuries not divisible by 400").</param>
public record LeapRule(
    int Frequency,
    int Offset,
    int DaysAdded,
    string? Exception
);

/// <summary>
/// How year counting behaves at era boundaries.
/// </summary>
public enum EraOverflowBehavior
{
    /// <summary>
    /// Year 3001 of First Age = Year 1 of Second Age.
    /// </summary>
    ContinueCounting,

    /// <summary>
    /// Era change resets to Year 1.
    /// </summary>
    ResetToOne,

    /// <summary>
    /// Allow "Year -50 of Second Age" (before era officially starts).
    /// </summary>
    NegativeYears
}
