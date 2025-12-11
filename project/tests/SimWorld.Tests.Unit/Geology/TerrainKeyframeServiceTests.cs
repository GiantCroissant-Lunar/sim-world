using SimWorld.Geology.Abstractions;
using SimWorld.Geology.Services;
using Xunit;

namespace SimWorld.Tests.Unit.Geology;

/// <summary>
/// Unit tests for <see cref="TerrainKeyframeService"/> (RFC-015).
/// </summary>
public class TerrainKeyframeServiceTests
{
    private readonly TerrainKeyframeService _service;
    private const string TestWorldId = "test_world";

    public TerrainKeyframeServiceTests()
    {
        _service = new TerrainKeyframeService();
    }

    [Fact]
    public async Task RegisterKeyframeAsync_ShouldSucceed_WhenKeyframeIsNew()
    {
        var keyframe = CreateKeyframe("kf_test_100Ma", tick: 1000);

        var result = await _service.RegisterKeyframeAsync(keyframe);

        Assert.True(result);
    }

    [Fact]
    public async Task RegisterKeyframeAsync_ShouldFail_WhenKeyframeExists()
    {
        var keyframe = CreateKeyframe("kf_test_duplicate", tick: 1000);
        await _service.RegisterKeyframeAsync(keyframe);

        var result = await _service.RegisterKeyframeAsync(keyframe);

        Assert.False(result);
    }

    [Fact]
    public async Task GetKeyframeAsync_ShouldReturnKeyframe_WhenExists()
    {
        var keyframe = CreateKeyframe("kf_test_get", tick: 1000);
        await _service.RegisterKeyframeAsync(keyframe);

        var result = await _service.GetKeyframeAsync("kf_test_get");

        Assert.NotNull(result);
        Assert.Equal("kf_test_get", result.Id);
    }

    [Fact]
    public async Task GetKeyframeAsync_ShouldReturnNull_WhenNotExists()
    {
        var result = await _service.GetKeyframeAsync("nonexistent");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetTimeline_ShouldReturnSortedKeyframes()
    {
        await _service.RegisterKeyframeAsync(CreateKeyframe("kf_test_c", tick: 3000));
        await _service.RegisterKeyframeAsync(CreateKeyframe("kf_test_a", tick: 1000));
        await _service.RegisterKeyframeAsync(CreateKeyframe("kf_test_b", tick: 2000));

        var timeline = _service.GetTimeline(TestWorldId);

        Assert.NotNull(timeline);
        Assert.Equal(3, timeline.Keyframes.Count);
        Assert.Equal(1000, timeline.Keyframes[0].Tick);
        Assert.Equal(2000, timeline.Keyframes[1].Tick);
        Assert.Equal(3000, timeline.Keyframes[2].Tick);
    }

    [Fact]
    public async Task GetActiveInterval_ShouldReturnNullPrevious_WhenBeforeFirstKeyframe()
    {
        await _service.RegisterKeyframeAsync(CreateKeyframe("kf_first", tick: 1000));

        var (previous, next, fraction) = _service.GetActiveInterval(TestWorldId, 500);

        Assert.Null(previous);
        Assert.NotNull(next);
        Assert.Equal("kf_first", next.Id);
    }

    [Fact]
    public async Task GetActiveInterval_ShouldReturnNullNext_WhenAfterLastKeyframe()
    {
        await _service.RegisterKeyframeAsync(CreateKeyframe("kf_last", tick: 1000));

        var (previous, next, fraction) = _service.GetActiveInterval(TestWorldId, 2000);

        Assert.NotNull(previous);
        Assert.Equal("kf_last", previous.Id);
        Assert.Null(next);
    }

    [Fact]
    public async Task GetActiveInterval_ShouldReturnBothKeyframes_WhenBetween()
    {
        await _service.RegisterKeyframeAsync(CreateKeyframe("kf_prev", tick: 1000));
        await _service.RegisterKeyframeAsync(CreateKeyframe("kf_next", tick: 2000));

        var (previous, next, fraction) = _service.GetActiveInterval(TestWorldId, 1500);

        Assert.NotNull(previous);
        Assert.NotNull(next);
        Assert.Equal("kf_prev", previous.Id);
        Assert.Equal("kf_next", next.Id);
        Assert.Equal(0.5f, fraction, precision: 3);
    }

    [Fact]
    public async Task GetActiveInterval_ShouldCalculateFractionCorrectly()
    {
        await _service.RegisterKeyframeAsync(CreateKeyframe("kf_start", tick: 0));
        await _service.RegisterKeyframeAsync(CreateKeyframe("kf_end", tick: 1000));

        var (_, _, fraction25) = _service.GetActiveInterval(TestWorldId, 250);
        var (_, _, fraction75) = _service.GetActiveInterval(TestWorldId, 750);

        Assert.Equal(0.25f, fraction25, precision: 3);
        Assert.Equal(0.75f, fraction75, precision: 3);
    }

    [Fact]
    public async Task GetCrossedKeyframes_ShouldReturnKeyframesCrossed()
    {
        await _service.RegisterKeyframeAsync(CreateKeyframe("kf_1", tick: 100));
        await _service.RegisterKeyframeAsync(CreateKeyframe("kf_2", tick: 200));
        await _service.RegisterKeyframeAsync(CreateKeyframe("kf_3", tick: 300));

        var crossed = _service.GetCrossedKeyframes(TestWorldId, 50, 250);

        Assert.Equal(2, crossed.Count);
        Assert.Contains(crossed, k => k.Id == "kf_1");
        Assert.Contains(crossed, k => k.Id == "kf_2");
    }

    [Fact]
    public async Task GetCrossedKeyframes_ShouldReturnEmpty_WhenNoCrossings()
    {
        await _service.RegisterKeyframeAsync(CreateKeyframe("kf_far", tick: 1000));

        var crossed = _service.GetCrossedKeyframes(TestWorldId, 0, 100);

        Assert.Empty(crossed);
    }

    [Fact]
    public async Task GetAnchoringConfig_ShouldReturnNone_WhenNoKeyframes()
    {
        var config = _service.GetAnchoringConfig("empty_world", 1000);

        Assert.Equal(0.0f, config.AnchorStrength);
    }

    [Fact]
    public async Task GetAnchoringConfig_ShouldReturnKeyframeAnchoring_WhenBetweenKeyframes()
    {
        var anchoring = new TerrainAnchoringConfig
        {
            AnchorStrength = 0.8f,
            MaxDriftClu = 1.5f,
            LockBathymetry = true
        };
        await _service.RegisterKeyframeAsync(CreateKeyframe("kf_anchored", tick: 1000, anchoring: anchoring));

        var config = _service.GetAnchoringConfig(TestWorldId, 500);

        Assert.Equal(0.8f, config.AnchorStrength);
        Assert.Equal(1.5f, config.MaxDriftClu);
        Assert.True(config.LockBathymetry);
    }

    private TerrainKeyframe CreateKeyframe(
        string id,
        long tick,
        TerrainAnchoringConfig? anchoring = null)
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
            Anchoring = anchoring ?? TerrainAnchoringConfig.Default
        };
    }
}
