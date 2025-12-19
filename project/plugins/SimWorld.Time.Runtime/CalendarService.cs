using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Time.Runtime;

/// <summary>
/// High-level service for working with calendars backed by a
/// <see cref="ICalendarDefinitionStore"/> and interpreted via
/// <see cref="CalendarInterpreter"/>.
/// </summary>
public sealed class CalendarService
{
    private readonly ICalendarDefinitionStore _store;
    private readonly CalendarInterpreter _interpreter;

    public CalendarService(ICalendarDefinitionStore store, CalendarInterpreter? interpreter = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _interpreter = interpreter ?? new CalendarInterpreter();
    }

    /// <summary>
    /// Gets a calendar definition by identifier.
    /// </summary>
    public Task<CalendarDefinition?> GetDefinitionAsync(string id, CancellationToken cancellationToken = default)
    {
        if (id is null)
        {
            throw new ArgumentNullException(nameof(id));
        }

        return _store.GetAsync(id, cancellationToken);
    }

    /// <summary>
    /// Loads a calendar definition and returns an executable <see cref="ICalendar"/>.
    /// Returns <c>null</c> when no definition exists for the specified identifier.
    /// </summary>
    public async Task<ICalendar?> GetCalendarAsync(string id, CancellationToken cancellationToken = default)
    {
        var definition = await GetDefinitionAsync(id, cancellationToken).ConfigureAwait(false);
        if (definition is null)
        {
            return null;
        }

        return _interpreter.CreateCalendar(definition);
    }

    /// <summary>
    /// Gets calendar definitions that are active at the specified canonical tick.
    /// </summary>
    public Task<IReadOnlyList<CalendarDefinition>> GetActiveDefinitionsAsync(CanonicalTick tick, CancellationToken cancellationToken = default)
        => _store.GetActiveAtAsync(tick, cancellationToken);

    /// <summary>
    /// Gets executable calendars that are active at the specified canonical tick.
    /// </summary>
    public async Task<IReadOnlyList<ICalendar>> GetActiveCalendarsAsync(CanonicalTick tick, CancellationToken cancellationToken = default)
    {
        var definitions = await GetActiveDefinitionsAsync(tick, cancellationToken).ConfigureAwait(false);
        var calendars = new List<ICalendar>(definitions.Count);

        foreach (var definition in definitions)
        {
            calendars.Add(_interpreter.CreateCalendar(definition));
        }

        return calendars.AsReadOnly();
    }
}
