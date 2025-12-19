using System;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Time;

/// <summary>
/// Interface for calendar systems that project canonical ticks onto cultural time periods.
/// Calendars are cultural constructs that map canonical time to human-meaningful periods.
/// </summary>
public interface ICalendar
{
    /// <summary>
    /// The tick when this calendar was invented/adopted.
    /// </summary>
    CanonicalTick OriginTick { get; }

    /// <summary>
    /// The culture that created this calendar.
    /// </summary>
    string? CultureId { get; }

    /// <summary>
    /// Convert a canonical tick to a calendar date string.
    /// Returns null if tick is before calendar origin.
    /// </summary>
    /// <param name="tick">The canonical tick to format.</param>
    /// <returns>Calendar date string, or null if tick is before origin.</returns>
    string? FormatDate(CanonicalTick tick);

    /// <summary>
    /// Parse a calendar date string to canonical tick.
    /// </summary>
    /// <param name="dateString">The calendar date string to parse.</param>
    /// <returns>Canonical tick, or null if parsing fails.</returns>
    CanonicalTick? ParseDate(string dateString);
}
