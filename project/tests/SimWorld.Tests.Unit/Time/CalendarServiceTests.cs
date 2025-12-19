using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Time;
using SimWorld.Time.Runtime;
using Xunit;

namespace SimWorld.Tests.Unit.Time;

public sealed class CalendarServiceTests
{
    private static CalendarDefinition CreateDefinition(string id, long originTick)
    {
        var origin = CanonicalTick.FromLong(originTick);
        var eras = new List<CalendarEra>
        {
            new("Era", origin, true)
        };

        return new CalendarDefinition
        {
            Id = id,
            Name = $"Calendar {id}",
            CultureId = "test_culture",
            OriginTick = origin,
            Eras = eras
        };
    }

    [Fact]
    public async Task GetCalendarAsync_returns_null_when_definition_missing()
    {
        var store = new InMemoryCalendarStore(Array.Empty<CalendarDefinition>());
        var service = new CalendarService(store);

        var calendar = await service.GetCalendarAsync("missing");

        Assert.Null(calendar);
    }

    [Fact]
    public async Task GetCalendarAsync_creates_calendar_from_definition()
    {
        var def = CreateDefinition("cal_1", originTick: 0);
        var store = new InMemoryCalendarStore(new[] { def });
        var service = new CalendarService(store);

        var calendar = await service.GetCalendarAsync("cal_1");

        Assert.NotNull(calendar);
        Assert.Equal("SimpleCalendar", calendar!.GetType().Name);
    }

    [Fact]
    public async Task GetActiveCalendarsAsync_returns_only_calendars_active_at_tick()
    {
        var early = CreateDefinition("early", originTick: 0);
        var later = CreateDefinition("later", originTick: 1_000_000);

        var store = new InMemoryCalendarStore(new[] { early, later });
        var service = new CalendarService(store);

        var atStart = await service.GetActiveCalendarsAsync(CanonicalTick.FromLong(0));
        Assert.Single(atStart);

        var atLater = await service.GetActiveCalendarsAsync(CanonicalTick.FromLong(1_000_000));
        Assert.Equal(2, atLater.Count);
    }

    private sealed class InMemoryCalendarStore : ICalendarDefinitionStore
    {
        private readonly Dictionary<string, CalendarDefinition> _definitions;

        public InMemoryCalendarStore(IEnumerable<CalendarDefinition> definitions)
        {
            if (definitions is null)
            {
                throw new ArgumentNullException(nameof(definitions));
            }

            _definitions = definitions.ToDictionary(d => d.Id, StringComparer.Ordinal);
        }

        public Task<CalendarDefinition?> GetAsync(string id, CancellationToken cancellationToken = default)
        {
            if (id is null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            _definitions.TryGetValue(id, out var def);
            return Task.FromResult(def);
        }

        public Task<IReadOnlyList<CalendarDefinition>> GetActiveAtAsync(CanonicalTick tick, CancellationToken cancellationToken = default)
        {
            var results = _definitions.Values
                .Where(d => d.OriginTick.Value <= tick.Value)
                .OrderBy(d => d.OriginTick.Value)
                .ToList()
                .AsReadOnly();

            return Task.FromResult((IReadOnlyList<CalendarDefinition>)results);
        }
    }
}
