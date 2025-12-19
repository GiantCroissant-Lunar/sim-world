using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Time;

/// <summary>
/// Represents a date in a calendar system.
/// </summary>
public record CalendarDate
{
    /// <summary>
    /// The era name (e.g., "First Age", "Second Age").
    /// </summary>
    public required string Era { get; init; }

    /// <summary>
    /// The year number within the current era.
    /// </summary>
    public required long Year { get; init; }

    /// <summary>
    /// The day number within the year (1-based).
    /// </summary>
    public required int Day { get; init; }

    /// <summary>
    /// The hour component (0-23).
    /// </summary>
    public required int Hour { get; init; }

    /// <summary>
    /// The minute component (0-59).
    /// </summary>
    public required int Minute { get; init; }

    /// <summary>
    /// The second component (0-59).
    /// </summary>
    public required int Second { get; init; }

    /// <summary>
    /// The millisecond component (0-999).
    /// </summary>
    public required int Millisecond { get; init; }

    /// <summary>
    /// The original canonical tick this date was converted from.
    /// </summary>
    public required CanonicalTick Tick { get; init; }

    /// <summary>
    /// Returns a string representation of the calendar date.
    /// </summary>
    public override string ToString()
    {
        return $"{Era} {Year}-{Day:D2} {Hour:D2}:{Minute:D2}:{Second:D2}.{Millisecond:D3}";
    }
}
