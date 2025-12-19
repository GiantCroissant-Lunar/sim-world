using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Globalization;
using SimWorld.Time;
using SimWorld.Time.Runtime;
using Xunit;

namespace SimWorld.Tests.Unit.Time;

public class CalendarInterpreterTests
{
    [Fact]
    public void CreateCalendar_Throws_WhenDefinitionIsNull()
    {
        var interpreter = new CalendarInterpreter();

        Assert.Throws<ArgumentNullException>(() => interpreter.CreateCalendar(null!));
    }

    [Fact]
    public void CreateCalendar_Throws_WhenNoErasDefined()
    {
        var interpreter = new CalendarInterpreter();

        var definition = new CalendarDefinition
        {
            Id = "calendar_no_eras",
            Name = "No Eras",
            OriginTick = new CanonicalTick(0),
            Eras = new List<CalendarEra>()
        };

        var ex = Assert.Throws<ArgumentException>(() => interpreter.CreateCalendar(definition));
        Assert.Equal("definition", ex.ParamName);
    }

    [Fact]
    public void CreateCalendar_ReturnsCalendar_WithMatchingMetadata()
    {
        var eras = new List<CalendarEra>
        {
            new("First Age", new CanonicalTick(0), true)
        };

        var definition = new CalendarDefinition
        {
            Id = "calendar_elvish",
            Name = "Elvish Reckoning",
            CultureId = "culture_elvish_highborn",
            OriginTick = new CanonicalTick(0),
            Eras = eras
        };

        var interpreter = new CalendarInterpreter();

        var calendar = interpreter.CreateCalendar(definition);

        Assert.NotNull(calendar);
        Assert.Equal(definition.OriginTick, calendar.OriginTick);
        Assert.Equal(definition.CultureId, calendar.CultureId);
    }

    [Fact]
    public void CreateCalendar_SingleEra_RoundTripsFormatAndParse()
    {
        var eras = new List<CalendarEra>
        {
            new("Age", new CanonicalTick(0), true)
        };

        var definition = new CalendarDefinition
        {
            Id = "calendar_roundtrip",
            Name = "RoundTrip Calendar",
            OriginTick = new CanonicalTick(0),
            Eras = eras,
            LeapRules = new LeapRules(365, new List<LeapRule>())
        };

        var interpreter = new CalendarInterpreter();
        var calendar = interpreter.CreateCalendar(definition);

        var ticksToTest = new[]
        {
            new CanonicalTick(0),
            new CanonicalTick(1),
            new CanonicalTick(1234567890)
        };

        foreach (var tick in ticksToTest)
        {
            var formatted = calendar.FormatDate(tick);
            Assert.NotNull(formatted);

            var parsed = calendar.ParseDate(formatted!);
            Assert.NotNull(parsed);
            Assert.Equal(tick, parsed!.Value);
        }
    }

    [Fact]
    public void CreateCalendar_MultiEra_UsesCorrectEraAroundBoundary()
    {
        const int daysInYear = 365;
        const long ticksPerDay = 24L * 60L * 60L * 1000L;
        var ticksPerYear = daysInYear * ticksPerDay;

        var era1 = new CalendarEra("First Age", new CanonicalTick(0), true);
        var era2Start = new CanonicalTick(ticksPerYear * 3); // Second Age begins at year 4
        var era2 = new CalendarEra("Second Age", era2Start, true);

        var definition = new CalendarDefinition
        {
            Id = "calendar_multi_era",
            Name = "Multi Era Calendar",
            OriginTick = new CanonicalTick(0),
            Eras = new List<CalendarEra> { era1, era2 },
            LeapRules = new LeapRules(daysInYear, new List<LeapRule>()),
            OverflowBehavior = EraOverflowBehavior.ResetToOne
        };

        var interpreter = new CalendarInterpreter();
        var calendar = interpreter.CreateCalendar(definition);

        var tickJustBeforeSecondAge = new CanonicalTick(era2Start.Value - 1);
        var tickAtSecondAgeStart = era2Start;

        var before = calendar.FormatDate(tickJustBeforeSecondAge);
        var at = calendar.FormatDate(tickAtSecondAgeStart);

        Assert.NotNull(before);
        Assert.NotNull(at);

        static (string era, long year) ParseEraAndYear(string formatted)
        {
            var parts = formatted.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            Assert.True(parts.Length >= 3, "Formatted date should have era, year-day, and time components.");

            // Last two tokens are always year-day and time; everything before that is the era name.
            var eraTokens = parts[..^2];
            var yearDayToken = parts[^2];

            var era = string.Join(" ", eraTokens);
            var yearDay = yearDayToken.Split('-');
            Assert.True(yearDay.Length >= 1, "Year-day component should contain a year.");

            var year = long.Parse(yearDay[0], CultureInfo.InvariantCulture);
            return (era, year);
        }

        var (eraBefore, yearBefore) = ParseEraAndYear(before!);
        var (eraAt, yearAt) = ParseEraAndYear(at!);

        Assert.Equal("First Age", eraBefore);
        Assert.Equal(3, yearBefore); // Last day of the 3rd year in First Age

        Assert.Equal("Second Age", eraAt);
        Assert.Equal(1, yearAt); // First day of the 1st year in Second Age
    }

    [Fact]
    public void CreateCalendar_SupportsAllOverflowBehaviors()
    {
        var eras = new List<CalendarEra>
        {
            new("Era", new CanonicalTick(0), true)
        };

        foreach (var behavior in Enum.GetValues<EraOverflowBehavior>())
        {
            var definition = new CalendarDefinition
            {
                Id = $"calendar_overflow_{behavior}",
                Name = $"Overflow {behavior}",
                OriginTick = new CanonicalTick(0),
                Eras = eras,
                OverflowBehavior = behavior,
                LeapRules = new LeapRules(365, new List<LeapRule>())
            };

            var interpreter = new CalendarInterpreter();
            var calendar = interpreter.CreateCalendar(definition);

            // Basic smoke test: formatting a valid tick should not throw
            var formatted = calendar.FormatDate(new CanonicalTick(0));
            Assert.NotNull(formatted);
        }
    }

    [Fact]
    public void GetCalendarKind_Throws_WhenDefinitionIsNull()
    {
        var interpreter = new CalendarInterpreter();

        Assert.Throws<ArgumentNullException>(() => interpreter.GetCalendarKind(null!));
    }

    [Fact]
    public void GetCalendarKind_ReturnsSingleEra_WhenOneEraNoCycles()
    {
        var definition = new CalendarDefinition
        {
            Id = "calendar_single_era",
            Name = "Single Era",
            OriginTick = new CanonicalTick(0),
            Eras = new List<CalendarEra>
            {
                new("Era", new CanonicalTick(0), true)
            }
        };

        var interpreter = new CalendarInterpreter();
        var kind = interpreter.GetCalendarKind(definition);

        Assert.Equal(CalendarKind.SingleEra, kind);
    }

    [Fact]
    public void GetCalendarKind_ReturnsMultiEra_WhenMultipleErasNoCycles()
    {
        var definition = new CalendarDefinition
        {
            Id = "calendar_multi_era_kind",
            Name = "Multi Era Kind",
            OriginTick = new CanonicalTick(0),
            Eras = new List<CalendarEra>
            {
                new("First Age", new CanonicalTick(0), true),
                new("Second Age", new CanonicalTick(1000), true)
            }
        };

        var interpreter = new CalendarInterpreter();
        var kind = interpreter.GetCalendarKind(definition);

        Assert.Equal(CalendarKind.MultiEra, kind);
    }

    [Fact]
    public void GetCalendarKind_ReturnsCyclical_WhenCyclesDefined()
    {
        var definition = new CalendarDefinition
        {
            Id = "calendar_cyclical_kind",
            Name = "Cyclical Kind",
            OriginTick = new CanonicalTick(0),
            Eras = new List<CalendarEra>
            {
                new("Epoch", new CanonicalTick(0), true)
            },
            Cycles = new List<CalendarCycle>
            {
                new("Great Cycle", 60, "years", false)
            }
        };

        var interpreter = new CalendarInterpreter();
        var kind = interpreter.GetCalendarKind(definition);

        Assert.Equal(CalendarKind.Cyclical, kind);
    }
}
