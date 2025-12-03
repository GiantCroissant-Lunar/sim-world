using SimWorld.Abstractions.Causality;
using SimWorld.Core.Causality;
using Xunit;

namespace SimWorld.Tests.Unit.Causality;

/// <summary>
/// Tests for PropagationController.
/// </summary>
public class PropagationControllerTests
{
    [Fact]
    public void ShouldContinue_ReturnsTrue_WhenUnderLimits()
    {
        var controller = new PropagationController();

        var result = controller.ShouldContinue("chain_001", 0);

        Assert.True(result);
    }

    [Fact]
    public void ShouldContinue_ReturnsFalse_WhenAtGlobalMaxDepth()
    {
        var controller = new PropagationController { GlobalMaxDepth = 5 };

        var result = controller.ShouldContinue("chain_001", 5);

        Assert.False(result);
    }

    [Fact]
    public void ShouldContinue_ReturnsFalse_WhenExceedsMaxEventsPerChain()
    {
        var controller = new PropagationController { MaxEventsPerChain = 3 };
        var chainId = "chain_002";

        // Record events
        controller.RecordEvent(chainId);
        controller.RecordEvent(chainId);
        controller.RecordEvent(chainId);

        var result = controller.ShouldContinue(chainId, 1);

        Assert.False(result);
    }

    [Fact]
    public void RecordEvent_IncrementsEventCount()
    {
        var controller = new PropagationController();
        var chainId = "chain_003";

        controller.RecordEvent(chainId);
        controller.RecordEvent(chainId);
        controller.RecordEvent(chainId);

        var stats = controller.GetChainStatistics(chainId);

        Assert.NotNull(stats);
        Assert.Equal(3, stats.EventCount);
    }

    [Fact]
    public void CompleteChain_MarksChainAsInactive()
    {
        var controller = new PropagationController();
        var chainId = "chain_004";

        controller.RecordEvent(chainId);
        controller.CompleteChain(chainId);

        var stats = controller.GetChainStatistics(chainId);

        Assert.NotNull(stats);
        Assert.False(stats.IsActive);
    }

    [Fact]
    public void GetChainStatistics_ReturnsNull_ForUnknownChain()
    {
        var controller = new PropagationController();

        var stats = controller.GetChainStatistics("unknown_chain");

        Assert.Null(stats);
    }

    [Fact]
    public void ShouldContinue_TracksStopReason_WhenDepthExceeded()
    {
        var controller = new PropagationController { GlobalMaxDepth = 2 };
        var chainId = "chain_005";

        controller.RecordEvent(chainId);
        controller.ShouldContinue(chainId, 2); // Should stop and record reason

        var stats = controller.GetChainStatistics(chainId);

        Assert.NotNull(stats);
        Assert.False(stats.IsActive);
        Assert.Contains("depth", stats.StopReason, StringComparison.OrdinalIgnoreCase);
    }
}
