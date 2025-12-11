using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Time.Primitives;

namespace SimWorld.Time.Services;

public interface IService
{
    CanonicalTick CurrentTick { get; }

    EpochMarker CurrentEpoch { get; }

    Task<IReadOnlyList<ICalendar>> GetActiveCalendarsAsync(
        CanonicalTick tick,
        CancellationToken ct = default);

    Task<ICalendar?> GetCalendarAsync(
        string calendarId,
        CancellationToken ct = default);
}
