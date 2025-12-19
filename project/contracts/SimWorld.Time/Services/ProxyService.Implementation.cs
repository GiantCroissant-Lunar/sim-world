using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Time.Services;

public partial class ProxyService : IService
{
    private IService Inner => _registry.Get<IService>();

    public CanonicalTick CurrentTick => Inner.CurrentTick;

    public EpochMarker CurrentEpoch => Inner.CurrentEpoch;

    public Task<IReadOnlyList<ICalendar>> GetActiveCalendarsAsync(
        CanonicalTick tick,
        CancellationToken ct = default) =>
        Inner.GetActiveCalendarsAsync(tick, ct);

    public Task<ICalendar?> GetCalendarAsync(
        string calendarId,
        CancellationToken ct = default) =>
        Inner.GetCalendarAsync(calendarId, ct);
}
