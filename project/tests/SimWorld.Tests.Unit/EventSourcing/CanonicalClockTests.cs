using System;
using Plate.TimeDete.Time.Primitives;
using System.Linq;
using System.Threading.Tasks;
using SimWorld.Time;
using SimWorld.Time.Runtime;
using Xunit;

namespace SimWorld.Tests.Unit.EventSourcing;

public class CanonicalClockTests
{
    [Fact]
    public void Ctor_NegativeInitialTick_Throws()
    {
        var epoch = new EpochMarker
        {
            Name = "Test",
            StartTick = new CanonicalTick(0),
            EndTickExclusive = null
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => new CanonicalClock(-1, epoch));
    }

    [Fact]
    public void DefaultCtor_StartsAtZeroWithDefaultEpoch()
    {
        var clock = new CanonicalClock();

        Assert.Equal(0, clock.CurrentTick.Value);
        Assert.Equal("Default", clock.CurrentEpoch.Name);
        Assert.Equal(0, clock.CurrentEpoch.StartTick.Value);
        Assert.Null(clock.CurrentEpoch.EndTickExclusive);
    }

    [Fact]
    public void Advance_Negative_Throws()
    {
        var clock = new CanonicalClock();
        Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(-1));
    }

    [Fact]
    public void Advance_Zero_DoesNotChangeTick()
    {
        var clock = new CanonicalClock();
        var before = clock.CurrentTick;

        clock.Advance(0);

        Assert.Equal(before.Value, clock.CurrentTick.Value);
    }

    [Fact]
    public void Advance_Positive_IncreasesTick()
    {
        var clock = new CanonicalClock();

        clock.Advance(5);

        Assert.Equal(5, clock.CurrentTick.Value);
    }

    [Fact]
    public async Task Advance_FromMultipleTasks_IsMonotonic()
    {
        var clock = new CanonicalClock();

        var tasks = Enumerable.Range(0, 10)
            .Select(_ => Task.Run(() =>
            {
                for (var i = 0; i < 100; i++)
                {
                    clock.Advance();
                }
            }))
            .ToArray();

        await Task.WhenAll(tasks);

        // 10 tasks * 100 increments each
        Assert.Equal(1000, clock.CurrentTick.Value);
    }

    [Fact]
    public void SetEpoch_UpdatesEpoch()
    {
        var clock = new CanonicalClock();

        var newEpoch = new EpochMarker
        {
            Name = "Next",
            StartTick = new CanonicalTick(100),
            EndTickExclusive = new CanonicalTick(200)
        };

        clock.SetEpoch(newEpoch);

        var epoch = clock.CurrentEpoch;

        Assert.Equal("Next", epoch.Name);
        Assert.Equal(new CanonicalTick(100), epoch.StartTick);
        Assert.NotNull(epoch.EndTickExclusive);
        Assert.Equal(new CanonicalTick(200), epoch.EndTickExclusive!.Value);
    }
}
