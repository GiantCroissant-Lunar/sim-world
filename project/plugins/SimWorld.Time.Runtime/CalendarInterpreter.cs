using System;
using System.Collections.Generic;
using SimWorld.Time;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Time.Runtime;

/// <summary>
/// Interprets <see cref="CalendarDefinition"/> instances and produces
/// executable <see cref="ICalendar"/> implementations.
/// Also provides lightweight diagnostics about calendar structure.
/// </summary>
public sealed class CalendarInterpreter
{
    /// <summary>
    /// Creates an <see cref="ICalendar"/> from a validated <see cref="CalendarDefinition"/>.
    /// </summary>
    /// <param name="definition">Calendar definition to interpret.</param>
    /// <returns>An <see cref="ICalendar"/> that implements the definition.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="definition"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the definition is structurally invalid.</exception>
    public ICalendar CreateCalendar(CalendarDefinition definition)
    {
        if (definition is null)
        {
            throw new ArgumentNullException(nameof(definition));
        }

        if (definition.Eras is null || definition.Eras.Count == 0)
        {
            throw new ArgumentException("CalendarDefinition must define at least one era.", nameof(definition));
        }

        // For now, we interpret definitions using the SimpleCalendar implementation.
        // More advanced interpreters (supporting complex leap rules and cycles)
        // can be introduced without changing the public contract of this service.
        return new SimpleCalendar(definition);
    }

    /// <summary>
    /// Classifies a calendar definition by structural kind for diagnostics and tooling.
    /// </summary>
    /// <param name="definition">Calendar definition to classify.</param>
    /// <returns>The structural kind of the calendar.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="definition"/> is null.</exception>
    public CalendarKind GetCalendarKind(CalendarDefinition definition)
    {
        if (definition is null)
        {
            throw new ArgumentNullException(nameof(definition));
        }

        var eraCount = definition.Eras?.Count ?? 0;
        var hasCycles = definition.Cycles is { Count: > 0 };

        if (hasCycles)
        {
            return CalendarKind.Cyclical;
        }

        if (eraCount > 1)
        {
            return CalendarKind.MultiEra;
        }

        return CalendarKind.SingleEra;
    }
}

/// <summary>
/// Structural kind of a calendar definition, used for diagnostics and tooling.
/// </summary>
public enum CalendarKind
{
    /// <summary>
    /// Calendar has exactly one era and no cycles.
    /// </summary>
    SingleEra,

    /// <summary>
    /// Calendar has multiple eras but no explicit cycles defined.
    /// </summary>
    MultiEra,

    /// <summary>
    /// Calendar defines one or more cycles (e.g., Mayan-style long count).
    /// </summary>
    Cyclical
}
