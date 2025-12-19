using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Time;
using SimWorld.Time.Runtime;
using AbstractionsCanonicalTick = Plate.TimeDete.Time.Primitives.CanonicalTick;
using TimeCanonicalTick = Plate.TimeDete.Time.Primitives.CanonicalTick;

namespace SimWorld.Core.Services;

/// <summary>
/// Projects canonical ticks to calendar references for world events.
/// Per RFC-004 §5.2, this populates the optional <see cref="WorldEvent.CalendarReferences"/>
/// field with cultural calendar representations.
/// </summary>
/// <remarks>
/// <para>
/// This service is designed to be used in two modes:
/// </para>
/// <list type="bullet">
/// <item>
/// <term>On-demand projection</term>
/// <description>Call <see cref="ProjectAsync"/> to enrich a single event for display/narrative purposes.</description>
/// </item>
/// <item>
/// <term>Batch projection</term>
/// <description>Call <see cref="ProjectManyAsync"/> to enrich multiple events (e.g., for export or UI).</description>
/// </item>
/// </list>
/// <para>
/// The canonical tick remains the source of truth; calendar references are derived projections.
/// </para>
/// </remarks>
public sealed class CalendarReferenceProjector
{
    private readonly CalendarService _calendarService;

    /// <summary>
    /// Initializes a new instance of the <see cref="CalendarReferenceProjector"/> class.
    /// </summary>
    /// <param name="calendarService">The calendar service for loading active calendars.</param>
    public CalendarReferenceProjector(CalendarService calendarService)
    {
        _calendarService = calendarService ?? throw new ArgumentNullException(nameof(calendarService));
    }

    /// <summary>
    /// Projects calendar references onto a world event.
    /// </summary>
    /// <param name="event">The world event to enrich.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A new event with <see cref="WorldEvent.CalendarReferences"/> populated.</returns>
    public async Task<WorldEvent> ProjectAsync(WorldEvent @event, CancellationToken cancellationToken = default)
    {
        if (@event is null)
        {
            throw new ArgumentNullException(nameof(@event));
        }

        var tick = new TimeCanonicalTick(@event.Tick);
        var calendars = await _calendarService.GetActiveCalendarsAsync(tick, cancellationToken).ConfigureAwait(false);
        var references = BuildCalendarReferences(calendars, tick);

        return @event with { CalendarReferences = references };
    }

    /// <summary>
    /// Projects calendar references onto multiple world events.
    /// </summary>
    /// <param name="events">The world events to enrich.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>New events with <see cref="WorldEvent.CalendarReferences"/> populated.</returns>
    public async Task<IReadOnlyList<WorldEvent>> ProjectManyAsync(
        IReadOnlyList<WorldEvent> events,
        CancellationToken cancellationToken = default)
    {
        if (events is null)
        {
            throw new ArgumentNullException(nameof(events));
        }

        if (events.Count == 0)
        {
            return events;
        }

        // Cache calendars by tick to avoid redundant lookups for events at the same tick
        var calendarCache = new Dictionary<long, IReadOnlyList<ICalendar>>();
        var result = new List<WorldEvent>(events.Count);

        foreach (var evt in events)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!calendarCache.TryGetValue(evt.Tick, out var calendars))
            {
                var tick = new TimeCanonicalTick(evt.Tick);
                calendars = await _calendarService.GetActiveCalendarsAsync(tick, cancellationToken).ConfigureAwait(false);
                calendarCache[evt.Tick] = calendars;
            }

            var references = BuildCalendarReferences(calendars, new TimeCanonicalTick(evt.Tick));
            result.Add(evt with { CalendarReferences = references });
        }

        return result.AsReadOnly();
    }

    /// <summary>
    /// Builds calendar references for a specific tick by querying active calendars.
    /// </summary>
    /// <param name="tick">The canonical tick to project.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>Dictionary mapping calendar IDs to formatted date strings.</returns>
    public async Task<IReadOnlyDictionary<string, string>?> BuildCalendarReferencesAsync(
        AbstractionsCanonicalTick tick,
        CancellationToken cancellationToken = default)
    {
        var timeTick = new TimeCanonicalTick(tick.Value);
        var calendars = await _calendarService.GetActiveCalendarsAsync(timeTick, cancellationToken).ConfigureAwait(false);
        return BuildCalendarReferences(calendars, timeTick);
    }

    private static IReadOnlyDictionary<string, string>? BuildCalendarReferences(
        IReadOnlyList<ICalendar> calendars,
        TimeCanonicalTick tick)
    {
        if (calendars.Count == 0)
        {
            return null;
        }

        var references = new Dictionary<string, string>();

        foreach (var calendar in calendars)
        {
            var formatted = calendar.FormatDate(tick);
            if (formatted is not null)
            {
                // Use culture ID as key, or generate a unique key if no culture
                var key = calendar.CultureId ?? $"calendar_{references.Count}";
                references[key] = formatted;
            }
        }

        return references.Count > 0 ? references : null;
    }
}
