using System.Collections.Generic;
using Plate.TimeDete.Time.Primitives;
using SimWorld.Time;
using Xunit;

namespace SimWorld.Tests.Unit.Time;

public class CalendarDefinitionTests
{
    [Fact]
    public void CanCreateCalendarDefinition_WithRequiredFields()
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
            OriginTick = new CanonicalTick(10_500_000),
            Eras = eras
        };

        Assert.Equal("calendar_elvish", definition.Id);
        Assert.Equal("Elvish Reckoning", definition.Name);
        Assert.Equal("culture_elvish_highborn", definition.CultureId);
        Assert.Equal(10_500_000, definition.OriginTick.Value);
        Assert.Single(definition.Eras);
        Assert.Equal(EraOverflowBehavior.ContinueCounting, definition.OverflowBehavior);
    }

    [Fact]
    public void CalendarEra_StoresNameStartTickAndResetFlag()
    {
        var era = new CalendarEra("Second Age", new CanonicalTick(13_500_000), true);

        Assert.Equal("Second Age", era.Name);
        Assert.Equal(13_500_000, era.StartTick.Value);
        Assert.True(era.ResetsYearCount);
    }

    [Fact]
    public void LeapRules_CanBeConstructed_WithRules()
    {
        var rules = new List<LeapRule>
        {
            new(4, 0, 1, null),
            new(100, 0, -1, "except centuries not divisible by 400")
        };

        var leapRules = new LeapRules(365, rules);

        Assert.Equal(365, leapRules.BaseYearLength);
        Assert.Equal(2, leapRules.Rules.Count);
        Assert.Equal(4, leapRules.Rules[0].Frequency);
        Assert.Equal(100, leapRules.Rules[1].Frequency);
    }

    [Fact]
    public void CalendarDefinition_CanHaveMultipleEras_AndExplicitOverflowBehavior()
    {
        var eras = new List<CalendarEra>
        {
            new("First Age", new CanonicalTick(0), true),
            new("Second Age", new CanonicalTick(1_000_000), false)
        };

        var definition = new CalendarDefinition
        {
            Id = "calendar_multi_era",
            Name = "Multi Era Calendar",
            OriginTick = new CanonicalTick(0),
            Eras = eras,
            OverflowBehavior = EraOverflowBehavior.ResetToOne
        };

        Assert.Equal(2, definition.Eras.Count);
        Assert.Equal("First Age", definition.Eras[0].Name);
        Assert.True(definition.Eras[0].ResetsYearCount);
        Assert.Equal("Second Age", definition.Eras[1].Name);
        Assert.False(definition.Eras[1].ResetsYearCount);
        Assert.Equal(EraOverflowBehavior.ResetToOne, definition.OverflowBehavior);
    }

    [Fact]
    public void CalendarDefinition_CanIncludeCycles()
    {
        var eras = new List<CalendarEra>
        {
            new("Epoch", new CanonicalTick(0), true)
        };

        var cycles = new List<CalendarCycle>
        {
            new("Great Cycle", 60, "years", false),
            new("Nested Cycle", 5, "years", true)
        };

        var definition = new CalendarDefinition
        {
            Id = "calendar_cyclical",
            Name = "Cyclical Calendar",
            OriginTick = new CanonicalTick(0),
            Eras = eras,
            Cycles = cycles
        };

        Assert.NotNull(definition.Cycles);
        Assert.Equal(2, definition.Cycles!.Count);
        Assert.Equal("Great Cycle", definition.Cycles[0].Name);
        Assert.Equal(60, definition.Cycles[0].Length);
        Assert.Equal("years", definition.Cycles[0].Unit);
        Assert.False(definition.Cycles[0].NestedIn);
        Assert.True(definition.Cycles[1].NestedIn);
    }

    [Fact]
    public void LeapRules_AllowsEmptyRuleList()
    {
        var leapRules = new LeapRules(360, new List<LeapRule>());

        Assert.Equal(360, leapRules.BaseYearLength);
        Assert.Empty(leapRules.Rules);
    }

    [Fact]
    public void CalendarDefinition_DefaultsOptionalFields_WhenNotProvided()
    {
        var eras = new List<CalendarEra>
        {
            new("Era", new CanonicalTick(0), true)
        };

        var definition = new CalendarDefinition
        {
            Id = "calendar_minimal",
            Name = "Minimal Calendar",
            OriginTick = new CanonicalTick(0),
            Eras = eras
        };

        Assert.Null(definition.Cycles);
        Assert.Null(definition.LeapRules);
        Assert.Equal(EraOverflowBehavior.ContinueCounting, definition.OverflowBehavior);
    }
}
