using SimWorld.Hydrology.Abstractions;
using Xunit;

namespace SimWorld.Tests.Unit.Hydrology;

/// <summary>
/// Unit tests for RiverSegment data model.
/// </summary>
public class RiverSegmentTests
{
    [Fact]
    public void RiverSegment_ModelConstruction_WithValidData_Succeeds()
    {
        // Arrange & Act
        var segment = new RiverSegment
        {
            Id = "segment_001",
            SourceRegionId = "region_mountain",
            TargetRegionId = "region_valley",
            VoronoiEdgeId = 42,
            Volume = 5000.0f,
            SedimentLoad = 0.5f,
            RiverId = "river_nile"
        };

        // Assert
        Assert.Equal("segment_001", segment.Id);
        Assert.Equal("region_mountain", segment.SourceRegionId);
        Assert.Equal("region_valley", segment.TargetRegionId);
        Assert.Equal(42, segment.VoronoiEdgeId);
        Assert.Equal(5000.0f, segment.Volume);
        Assert.Equal(0.5f, segment.SedimentLoad);
        Assert.Equal("river_nile", segment.RiverId);
    }

    [Fact]
    public void RiverSegment_UpstreamDownstreamRelationship_IsCorrect()
    {
        // Arrange - River flows from source to target (downstream)
        var segment = new RiverSegment
        {
            Id = "segment_upstream",
            SourceRegionId = "region_upstream",
            TargetRegionId = "region_downstream",
            VoronoiEdgeId = 100,
            Volume = 1000.0f,
            SedimentLoad = 0.2f,
            RiverId = "river_001"
        };

        // Assert - Direction is implicit in Source -> Target naming
        Assert.NotEqual(segment.SourceRegionId, segment.TargetRegionId);
        Assert.Equal("region_upstream", segment.SourceRegionId);
        Assert.Equal("region_downstream", segment.TargetRegionId);
    }

    [Fact]
    public void RiverSegment_VoronoiEdgeIntegration_LinksToSpatialGraph()
    {
        // Arrange
        var voronoiEdgeId = 256;

        // Act
        var segment = new RiverSegment
        {
            Id = "segment_voronoi",
            SourceRegionId = "region_a",
            TargetRegionId = "region_b",
            VoronoiEdgeId = voronoiEdgeId,
            Volume = 3000.0f,
            SedimentLoad = 0.3f,
            RiverId = "river_test"
        };

        // Assert - VoronoiEdgeId links river to spatial graph
        Assert.Equal(256, segment.VoronoiEdgeId);
    }

    [Theory]
    [InlineData(100.0f, 0.1f)]     // Small stream
    [InlineData(5000.0f, 0.5f)]    // Medium river
    [InlineData(50000.0f, 2.0f)]   // Large river
    public void RiverSegment_WithDifferentFlowRates_CreatesCorrectly(float volume, float sediment)
    {
        // Arrange & Act
        var segment = new RiverSegment
        {
            Id = $"segment_v{volume}",
            SourceRegionId = "region_src",
            TargetRegionId = "region_dst",
            VoronoiEdgeId = 1,
            Volume = volume,
            SedimentLoad = sediment,
            RiverId = "river_variable"
        };

        // Assert
        Assert.Equal(volume, segment.Volume);
        Assert.Equal(sediment, segment.SedimentLoad);
    }

    [Fact]
    public void RiverSegment_MultipleSegmentsSameRiver_ShareRiverId()
    {
        // Arrange - Simulate a river with 3 segments
        var segment1 = new RiverSegment
        {
            Id = "segment_001",
            SourceRegionId = "region_source",
            TargetRegionId = "region_middle",
            VoronoiEdgeId = 10,
            Volume = 100.0f,
            SedimentLoad = 0.1f,
            RiverId = "river_great"
        };

        var segment2 = new RiverSegment
        {
            Id = "segment_002",
            SourceRegionId = "region_middle",
            TargetRegionId = "region_mouth",
            VoronoiEdgeId = 11,
            Volume = 200.0f,
            SedimentLoad = 0.2f,
            RiverId = "river_great"
        };

        // Assert - Same river system
        Assert.Equal(segment1.RiverId, segment2.RiverId);
        Assert.Equal("river_great", segment1.RiverId);
    }

    [Fact]
    public void RiverSegment_RecordEquality_WorksCorrectly()
    {
        // Arrange
        var segment1 = new RiverSegment
        {
            Id = "segment_eq",
            SourceRegionId = "region_a",
            TargetRegionId = "region_b",
            VoronoiEdgeId = 5,
            Volume = 1000.0f,
            SedimentLoad = 0.5f,
            RiverId = "river_eq"
        };

        var segment2 = new RiverSegment
        {
            Id = "segment_eq",
            SourceRegionId = "region_a",
            TargetRegionId = "region_b",
            VoronoiEdgeId = 5,
            Volume = 1000.0f,
            SedimentLoad = 0.5f,
            RiverId = "river_eq"
        };

        // Act & Assert
        Assert.Equal(segment1.Id, segment2.Id);
        Assert.Equal(segment1.SourceRegionId, segment2.SourceRegionId);
        Assert.Equal(segment1.TargetRegionId, segment2.TargetRegionId);
        Assert.Equal(segment1.VoronoiEdgeId, segment2.VoronoiEdgeId);
    }
}
