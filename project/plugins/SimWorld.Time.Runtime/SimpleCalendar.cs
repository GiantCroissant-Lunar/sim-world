using System;
using System.Linq;
using SimWorld.Time;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Time.Runtime;

/// <summary>
/// Simple implementation of ICalendar for testing and basic calendar functionality.
/// </summary>
public class SimpleCalendar : ICalendar
{
    private readonly CalendarDefinition _definition;

    /// <summary>
    /// Initializes a new SimpleCalendar.
    /// </summary>
    /// <param name="definition">The calendar definition.</param>
    public SimpleCalendar(CalendarDefinition definition)
    {
        _definition = definition ?? throw new ArgumentNullException(nameof(definition));
    }

    /// <summary>
    /// The tick when this calendar was invented/adopted.
    /// </summary>
    public CanonicalTick OriginTick => _definition.OriginTick;

    /// <summary>
    /// The culture that created this calendar.
    /// </summary>
    public string? CultureId => _definition.CultureId;

    /// <summary>
    /// Convert a canonical tick to a calendar date string.
    /// Returns null if tick is before calendar origin.
    /// </summary>
    /// <param name="tick">The canonical tick to format.</param>
    /// <returns>Calendar date string, or null if tick is before origin.</returns>
    public string? FormatDate(CanonicalTick tick)
    {
        if (tick < OriginTick)
            return null;

        var calendarDate = ToCalendarDate(_definition, tick);
        return calendarDate.ToString();
    }

    /// <summary>
    /// Parse a calendar date string to canonical tick.
    /// </summary>
    /// <param name="dateString">The calendar date string to parse.</param>
    /// <returns>Canonical tick, or null if parsing fails.</returns>
    public CanonicalTick? ParseDate(string dateString)
    {
        if (string.IsNullOrWhiteSpace(dateString))
            return null;

        // Simple parsing for format "Era Year-Day Hour:Minute:Second.Millisecond"
        // This is a basic implementation - in a real system this would be more sophisticated
        try
        {
            var parts = dateString.Split(' ');
            if (parts.Length < 3)
                return null;

            var era = parts[0];
            var yearDay = parts[1].Split('-');
            if (yearDay.Length != 2)
                return null;

            if (!long.TryParse(yearDay[0], out var year) || !int.TryParse(yearDay[1], out var day))
                return null;

            var timePart = parts[2];
            var timeComponents = timePart.Split(':');
            if (timeComponents.Length < 3)
                return null;

            if (!int.TryParse(timeComponents[0], out var hour) ||
                !int.TryParse(timeComponents[1], out var minute))
                return null;

            var secondPart = timeComponents[2].Split('.');
            if (secondPart.Length != 2)
                return null;

            if (!int.TryParse(secondPart[0], out var second) ||
                !int.TryParse(secondPart[1], out var millisecond))
                return null;

            var calendarDate = new CalendarDate
            {
                Era = era,
                Year = year,
                Day = day,
                Hour = hour,
                Minute = minute,
                Second = second,
                Millisecond = millisecond,
                Tick = CanonicalTick.Genesis // Will be calculated below
            };

            return ToCanonicalTick(_definition, calendarDate);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Converts canonical tick to calendar date for a specific calendar.
    /// </summary>
    private static CalendarDate ToCalendarDate(CalendarDefinition calendar, CanonicalTick tick)
    {
        // Calculate years since origin
        var ticksSinceOrigin = tick.Value - calendar.OriginTick.Value;

        // Find current era
        var currentEra = calendar.Eras
            .OrderByDescending(e => e.StartTick.Value)
            .FirstOrDefault(e => e.StartTick.Value <= tick.Value) ?? calendar.Eras.First();

        var ticksInCurrentEra = tick.Value - currentEra.StartTick.Value;

        // Simple year calculation (365 days per year as baseline)
        var daysInYear = calendar.LeapRules?.BaseYearLength ?? 365;
        var ticksPerDay = 24L * 60L * 60L * 1000L; // 24 hours * 60 minutes * 60 seconds * 1000 ticks per second
        var ticksPerYear = daysInYear * ticksPerDay;

        var yearsInEra = ticksInCurrentEra / ticksPerYear;
        var yearNumber = currentEra.ResetsYearCount ? yearsInEra + 1 : yearsInEra;

        // Calculate remaining components
        var remainingTicks = ticksInCurrentEra % ticksPerYear;
        var dayOfYear = (remainingTicks / ticksPerDay) + 1;
        var ticksInDay = remainingTicks % ticksPerDay;

        var hour = (int)(ticksInDay / (60L * 60L * 1000L));
        var remainingHourTicks = ticksInDay % (60L * 60L * 1000L);

        var minute = (int)(remainingHourTicks / (60L * 1000L));
        var second = (int)((remainingHourTicks % (60L * 1000L)) / 1000L);
        var millisecond = (int)(remainingHourTicks % 1000L);

        return new CalendarDate
        {
            Era = currentEra.Name,
            Year = yearNumber,
            Day = (int)dayOfYear,
            Hour = hour,
            Minute = minute,
            Second = second,
            Millisecond = millisecond,
            Tick = tick
        };
    }

    /// <summary>
    /// Converts calendar date to canonical tick for a specific calendar.
    /// </summary>
    private static CanonicalTick ToCanonicalTick(CalendarDefinition calendar, CalendarDate date)
    {
        // Find era
        var era = calendar.Eras.FirstOrDefault(e => e.Name == date.Era);
        if (era == null)
            throw new ArgumentException($"Era '{date.Era}' not found in calendar");

        // Calculate ticks from era start
        var daysInYear = calendar.LeapRules?.BaseYearLength ?? 365;
        var ticksPerDay = 24L * 60L * 60L * 1000L;
        var ticksPerYear = daysInYear * ticksPerDay;

        var yearsInEra = era.ResetsYearCount ? date.Year - 1 : date.Year;
        var eraTicks = yearsInEra * ticksPerYear;

        // Add day, time components
        var dayTicks = (date.Day - 1) * ticksPerDay;
        var timeTicks = date.Hour * (60L * 60L * 1000L) +
                       date.Minute * (60L * 1000L) +
                       date.Second * 1000L +
                       date.Millisecond;

        var totalTicks = calendar.OriginTick.Value + era.StartTick.Value + eraTicks + dayTicks + timeTicks;

        return CanonicalTick.FromLong(totalTicks);
    }
}
