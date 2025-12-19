using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Time;
using Plate.TimeDete.Time.Primitives;
using SimWorld.Time.Services;

namespace SimWorld.Time.Services;

public sealed class Service : IService
{
    private readonly ICanonicalClock _clock;
    private readonly SimWorld.Time.Runtime.CalendarService _calendarService;

    public Service(ICanonicalClock clock, SimWorld.Time.Runtime.CalendarService calendarService)
    {
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _calendarService = calendarService ?? throw new ArgumentNullException(nameof(calendarService));
    }

    public CanonicalTick CurrentTick => _clock.CurrentTick;

    public EpochMarker CurrentEpoch => _clock.CurrentEpoch;

    public Task<IReadOnlyList<ICalendar>> GetActiveCalendarsAsync(
        CanonicalTick tick,
        CancellationToken ct = default)
    {
        return _calendarService.GetActiveCalendarsAsync(tick, ct);
    }

    public Task<ICalendar?> GetCalendarAsync(
        string calendarId,
        CancellationToken ct = default)
    {
        return _calendarService.GetCalendarAsync(calendarId, ct);
    }
}
