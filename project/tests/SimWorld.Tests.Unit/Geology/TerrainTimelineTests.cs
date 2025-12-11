using SimWorld.Geology.Abstractions;
using Xunit;

namespace SimWorld.Tests.Unit.Geology;

/// <summary>
/// Unit tests for <see cref="TerrainTimeline"/> (RFC-015).
/// </summary>
public class TerrainTimelineTests
{
    private const string TestWorldId = "test_world";

    [Fact]
    public void FromKeyframes_ShouldSortByTickAscending()
    {
        var keyframes = new[]
        {
            CreateKeyframe("kf_c", tick: 300),
            CreateKeyframe("kf_a", tick: 100),
            CreateKeyframe("kf_b", tick: 200)
        };

        var timeline = TerrainTimeline.FromKeyframes(TestWorldId, keyframes);

        Assert.Equal(100, timeline.Keyframes[0].Tick);
        Assert.Equal(200, timeline.Keyframes[1].Tick);
        Assert.Equal(300, timeline.Keyframes[2].Tick);
    }

    [Fact]
    public void EarliestTick_ShouldReturnFirstKeyframeTick()
    {
        var keyframes = new[]
        {
            CreateKeyframe("kf_1", tick: 100),
            CreateKeyframe("kf_2", tick: 200)
        };
        var timeline = TerrainTimeline.FromKeyframes(TestWorldId, keyframes);

        Assert.Equal(100, timeline.EarliestTick);
    }

    [Fact]
    public void LatestTick_ShouldReturnLastKeyframeTick()
    {
        var keyframes = new[]
        {
            CreateKeyframe("kf_1", tick: 100),
            CreateKeyframe("kf_2", tick: 200)
        };
        var timeline = TerrainTimeline.FromKeyframes(TestWorldId, keyframes);

        Assert.Equal(200, timeline.LatestTick);
    }

    [Fact]
    public void EarliestTick_ShouldReturnNull_WhenEmpty()
    {
        var timeline = TerrainTimeline.FromKeyframes(TestWorldId, Array.Empty<TerrainKeyframe>());

        Assert.Null(timeline.EarliestTick);
    }

    [Fact]
    public void GetInterval_ShouldReturnBothNull_WhenEmpty()
    {
        var timeline = TerrainTimeline.FromKeyframes(TestWorldId, Array.Empty<TerrainKeyframe>());

        var (previous, next, fraction) = timeline.GetInterval(1000);

        Assert.Null(previous);
        Assert.Null(next);
        Assert.Equal(0f, fraction);
    }

    [Fact]
    public void GetInterval_ShouldReturnNullPrevious_WhenBeforeFirst()
    {
        var keyframes = new[] { CreateKeyframe("kf_first", tick: 1000) };
        var timeline = TerrainTimeline.FromKeyframes(TestWorldId, keyframes);

        var (previous, next, fraction) = timeline.GetInterval(500);

        Assert.Null(previous);
        Assert.NotNull(next);
        Assert.Equal(1000, next.Tick);
    }

    [Fact]
    public void GetInterval_ShouldReturnNullNext_WhenAfterLast()
    {
        var keyframes = new[] { CreateKeyframe("kf_last", tick: 1000) };
        var timeline = TerrainTimeline.FromKeyframes(TestWorldId, keyframes);

        var (previous, next, fraction) = timeline.GetInterval(2000);

        Assert.NotNull(previous);
        Assert.Null(next);
        Assert.Equal(1000, previous.Tick);
    }

    [Fact]
    public void GetInterval_ShouldReturnCorrectInterval_WhenBetweenKeyframes()
    {
        var keyframes = new[]
        {
            CreateKeyframe("kf_1", tick: 0),
            CreateKeyframe("kf_2", tick: 1000),
            CreateKeyframe("kf_3", tick: 2000)
        };
        var timeline = TerrainTimeline.FromKeyframes(TestWorldId, keyframes);

        var (previous, next, fraction) = timeline.GetInterval(1500);

        Assert.NotNull(previous);
        Assert.NotNull(next);
        Assert.Equal(1000, previous.Tick);
        Assert.Equal(2000, next.Tick);
        Assert.Equal(0.5f, fraction, precision: 3);
    }

    [Fact]
    public void GetInterval_FractionShouldBeZero_AtKeyframeStart()
    {
        var keyframes = new[]
        {
            CreateKeyframe("kf_1", tick: 0),
            CreateKeyframe("kf_2", tick: 1000)
        };
        var timeline = TerrainTimeline.FromKeyframes(TestWorldId, keyframes);

        var (_, _, fraction) = timeline.GetInterval(0);

        Assert.Equal(0f, fraction);
    }

    [Fact]
    public void GetInterval_FractionShouldApproachOne_NearKeyframeEnd()
    {
        var keyframes = new[]
        {
            CreateKeyframe("kf_1", tick: 0),
            CreateKeyframe("kf_2", tick: 1000)
        };
        var timeline = TerrainTimeline.FromKeyframes(TestWorldId, keyframes);

        var (_, _, fraction) = timeline.GetInterval(999);

        Assert.True(fraction > 0.99f);
    }

    private TerrainKeyframe CreateKeyframe(string id, long tick)
    {
        return new TerrainKeyframe
        {
            Id = id,
            WorldId = TestWorldId,
            Tick = tick,
            SourceKind = TerrainKeyframeSourceKind.ExternalDataset,
            ExternalSourceId = "TestDEM",
            ExternalSourceVersion = "1.0.0",
            HeightfieldChecksum = "sha256:" + new string('a', 64),
            Anchoring = TerrainAnchoringConfig.Default
        };
    }
}
