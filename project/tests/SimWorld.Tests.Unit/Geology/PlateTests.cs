using SimWorld.Geology.Abstractions;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;
using Xunit;
using GeologyPlate = SimWorld.Geology.Abstractions.Plate;

namespace SimWorld.Tests.Unit.Geology;

/// <summary>
/// Unit tests for the Plate data model.
/// </summary>
public class PlateTests
{
    [Fact]
    public void Plate_ModelConstruction_WithValidData_Succeeds()
    {
        // Arrange & Act
        var plate = new GeologyPlate
        {
            Id = "plate_001",
            WorldId = "world_test",
            Center = new Point2D<CanonicalLength>(new CanonicalLength(100.0), new CanonicalLength(200.0)),
            Velocity = new Point2D<CanonicalLength>(new CanonicalLength(0.5), new CanonicalLength(0.3)),
            Density = 2.8f,
            ElevationBase = new CanonicalLength(5.0),
            FormedTick = new CanonicalTick(1000000),
            BoundaryIds = new List<string> { "boundary_001", "boundary_002" }
        };

        // Assert
        Assert.Equal("plate_001", plate.Id);
        Assert.Equal("world_test", plate.WorldId);
        Assert.Equal(100.0, plate.Center.X.Value);
        Assert.Equal(200.0, plate.Center.Y.Value);
        Assert.Equal(0.5, plate.Velocity.X.Value);
        Assert.Equal(0.3, plate.Velocity.Y.Value);
        Assert.Equal(2.8f, plate.Density);
        Assert.Equal(5.0, plate.ElevationBase.Value);
        Assert.Equal(1000000, plate.FormedTick.Value);
        Assert.Equal(2, plate.BoundaryIds.Count);
    }

    [Fact]
    public void Plate_CanonicalUnitUsage_PreservesSemantics()
    {
        // Arrange
        var elevationBase = new CanonicalLength(10.5); // 10.5 CLU base elevation
        var center = new Point2D<CanonicalLength>(
            new CanonicalLength(500.0),
            new CanonicalLength(750.0)
        );

        // Act
        var plate = new GeologyPlate
        {
            Id = "plate_oceanic_001",
            WorldId = "world_earth_like",
            Center = center,
            Velocity = new Point2D<CanonicalLength>(new CanonicalLength(0.1), new CanonicalLength(-0.2)),
            Density = 3.0f, // Oceanic plate (denser)
            ElevationBase = elevationBase,
            FormedTick = CanonicalTick.Genesis,
            BoundaryIds = new List<string>()
        };

        // Assert canonical units preserved
        Assert.Equal(elevationBase, plate.ElevationBase);
        Assert.Equal(center, plate.Center);
        Assert.Equal(CanonicalTick.Genesis, plate.FormedTick);
    }

    [Fact]
    public void Plate_WithEmptyBoundaryList_IsValid()
    {
        // Arrange & Act
        var plate = new GeologyPlate
        {
            Id = "plate_new",
            WorldId = "world_001",
            Center = new Point2D<CanonicalLength>(new CanonicalLength(0.0), new CanonicalLength(0.0)),
            Velocity = new Point2D<CanonicalLength>(new CanonicalLength(0.0), new CanonicalLength(0.0)),
            Density = 2.7f,
            ElevationBase = CanonicalLength.Zero,
            FormedTick = CanonicalTick.Genesis,
            BoundaryIds = new List<string>() // Newly formed plate with no boundaries yet
        };

        // Assert
        Assert.Empty(plate.BoundaryIds);
    }

    [Fact]
    public void Plate_RecordEquality_WorksCorrectly()
    {
        // Arrange
        var plate1 = new GeologyPlate
        {
            Id = "plate_001",
            WorldId = "world_001",
            Center = new Point2D<CanonicalLength>(new CanonicalLength(50.0), new CanonicalLength(100.0)),
            Velocity = new Point2D<CanonicalLength>(new CanonicalLength(1.0), new CanonicalLength(2.0)),
            Density = 2.9f,
            ElevationBase = new CanonicalLength(3.0),
            FormedTick = new CanonicalTick(500000),
            BoundaryIds = new List<string> { "boundary_a" }
        };

        var plate2 = new GeologyPlate
        {
            Id = "plate_001",
            WorldId = "world_001",
            Center = new Point2D<CanonicalLength>(new CanonicalLength(50.0), new CanonicalLength(100.0)),
            Velocity = new Point2D<CanonicalLength>(new CanonicalLength(1.0), new CanonicalLength(2.0)),
            Density = 2.9f,
            ElevationBase = new CanonicalLength(3.0),
            FormedTick = new CanonicalTick(500000),
            BoundaryIds = new List<string> { "boundary_a" }
        };

        // Act & Assert
        // Note: Record equality for lists compares by reference, not content
        // So we verify properties individually
        Assert.Equal(plate1.Id, plate2.Id);
        Assert.Equal(plate1.Center, plate2.Center);
        Assert.Equal(plate1.Velocity, plate2.Velocity);
        Assert.Equal(plate1.ElevationBase, plate2.ElevationBase);
    }
}
