using System;
using System.Collections.Generic;
using System.Linq;
using SimWorld.Time;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Time.Runtime;

/// <summary>
/// Service for managing calendar systems.
/// </summary>
public class CalendarManager
{
    private readonly Dictionary<string, ICalendar> _calendars;

    public CalendarManager()
    {
        _calendars = new Dictionary<string, ICalendar>();
    }

    /// <summary>
    /// Gets a calendar by ID.
    /// </summary>
    /// <param name="calendarId">The calendar ID.</param>
    /// <returns>The calendar, or null if not found.</returns>
    public ICalendar? GetCalendar(string calendarId)
    {
        _calendars.TryGetValue(calendarId, out var calendar);
        return calendar;
    }

    /// <summary>
    /// Registers a new calendar.
    /// </summary>
    /// <param name="calendarId">The calendar ID.</param>
    /// <param name="calendar">The calendar to register.</param>
    public void RegisterCalendar(string calendarId, ICalendar calendar)
    {
        if (calendarId == null)
            throw new ArgumentNullException(nameof(calendarId));
        if (calendar == null)
            throw new ArgumentNullException(nameof(calendar));

        _calendars[calendarId] = calendar;
    }

    /// <summary>
    /// Gets all registered calendar IDs.
    /// </summary>
    /// <returns>Collection of all calendar IDs.</returns>
    public IReadOnlyCollection<string> GetAllCalendarIds()
    {
        return _calendars.Keys.ToList().AsReadOnly();
    }
}
