using SimWorld.Spatial.Abstractions;
using Xunit;

namespace SimWorld.Tests.Unit.Space;

public class VertexStitcherTests
{
    [Fact]
    public void StitchRegions_SnapsNearbyVertices()
    {
        var regionA = new[]
        {
            new Point2(0, 0),
            new Point2(10, 0),
            new Point2(10, 10),
            new Point2(0, 10)
        };

        var regionB = new[]
        {
            new Point2(10.0000000001, 0),  // Very close to A's vertex
            new Point2(20, 0),
            new Point2(20, 10),
            new Point2(10.0000000001, 10)  // Very close to A's vertex
        };

        var (stitchedA, stitchedB) = VertexStitcher.StitchRegions(regionA, regionB);

        Assert.Equal(regionA[1], stitchedB[0]);
        Assert.Equal(regionA[2], stitchedB[3]);
    }

    [Fact]
    public void StitchRegions_PreservesNonSharedVertices()
    {
        var regionA = new[]
        {
            new Point2(0, 0),
            new Point2(10, 0),
            new Point2(5, 10)
        };

        var regionB = new[]
        {
            new Point2(100, 100),
            new Point2(200, 100),
            new Point2(150, 200)
        };

        var (stitchedA, stitchedB) = VertexStitcher.StitchRegions(regionA, regionB);

        Assert.Equal(regionA, stitchedA);
        Assert.Equal(regionB, stitchedB);
    }

    [Fact]
    public void FindSharedVertices_ReturnsMatchingPoints()
    {
        var regionA = new[]
        {
            new Point2(0, 0),
            new Point2(10, 0),
            new Point2(10, 10),
            new Point2(0, 10)
        };

        var regionB = new[]
        {
            new Point2(10, 0),
            new Point2(20, 0),
            new Point2(20, 10),
            new Point2(10, 10)
        };

        var shared = VertexStitcher.FindSharedVertices(regionA, regionB);

        Assert.Equal(2, shared.Count);
        Assert.Contains(new Point2(10, 0), shared);
        Assert.Contains(new Point2(10, 10), shared);
    }

    [Fact]
    public void FindSharedVertices_ReturnsEmpty_WhenNoOverlap()
    {
        var regionA = new[]
        {
            new Point2(0, 0),
            new Point2(10, 0),
            new Point2(5, 10)
        };

        var regionB = new[]
        {
            new Point2(100, 100),
            new Point2(200, 100),
            new Point2(150, 200)
        };

        var shared = VertexStitcher.FindSharedVertices(regionA, regionB);

        Assert.Empty(shared);
    }

    [Fact]
    public void FindSharedEdges_FindsReversedEdge()
    {
        // Region A has edge (10,0) -> (10,10) in CCW order
        var regionA = new[]
        {
            new Point2(0, 0),
            new Point2(10, 0),
            new Point2(10, 10),
            new Point2(0, 10)
        };

        // Region B has edge (10,10) -> (10,0) in CCW order (reversed from A)
        var regionB = new[]
        {
            new Point2(10, 10),
            new Point2(10, 0),
            new Point2(20, 0),
            new Point2(20, 10)
        };

        var sharedEdges = VertexStitcher.FindSharedEdges(regionA, regionB);

        Assert.Single(sharedEdges);
        Assert.Equal(new Point2(10, 0), sharedEdges[0].Start);
        Assert.Equal(new Point2(10, 10), sharedEdges[0].End);
    }

    [Fact]
    public void FindSharedEdges_ReturnsEmpty_WhenNoSharedEdge()
    {
        var regionA = new[]
        {
            new Point2(0, 0),
            new Point2(10, 0),
            new Point2(5, 10)
        };

        var regionB = new[]
        {
            new Point2(100, 100),
            new Point2(200, 100),
            new Point2(150, 200)
        };

        var sharedEdges = VertexStitcher.FindSharedEdges(regionA, regionB);

        Assert.Empty(sharedEdges);
    }

    [Fact]
    public void StitchRegions_ThrowsOnNullInput()
    {
        var region = new[] { new Point2(0, 0), new Point2(10, 0), new Point2(5, 10) };

        Assert.Throws<System.ArgumentNullException>(() => VertexStitcher.StitchRegions(null!, region));
        Assert.Throws<System.ArgumentNullException>(() => VertexStitcher.StitchRegions(region, null!));
    }
}
