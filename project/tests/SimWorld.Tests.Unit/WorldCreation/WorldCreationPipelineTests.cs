using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Geology;
using SimWorld.Abstractions.Space;
using SimWorld.Abstractions.WorldCreation;
using SimWorld.Core.Services.WorldCreation;
using Xunit;

namespace SimWorld.Tests.Unit.WorldCreation;

public class WorldCreationPipelineTests
{
    [Fact]
    public async Task CreateWorldAsync_Should_ExecuteAllStages()
    {
        // Arrange
        var config = WorldPresets.EarthLike("TestWorld", 42);

        // Mock dependencies
        var mockEventStore = new Mock<IEventStore>();
        var mockWorldRepository = new Mock<IWorldRepository>();
        var mockRegionRepository = new Mock<IRegionRepository>();
        var mockHeightfieldService = new Mock<IHeightfieldService>();
        var mockPrimordialLexemeRepository = new Mock<IPrimordialLexemeRepository>();
        var mockPrimordialNameGenerator = new Mock<IPrimordialNameGenerator>();
        var mockVoronoiSubdivider = new Mock<IHierarchicalVoronoiSubdivider>();

        // Setup mocks
        mockEventStore.Setup(e => e.AppendEvent(It.IsAny<WorldEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        mockWorldRepository.Setup(w => w.Create(It.IsAny<World>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        mockRegionRepository.Setup(r => r.GetAllAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new System.Collections.Generic.List<Region>());

        mockHeightfieldService.Setup(h => h.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        mockPrimordialLexemeRepository.Setup(l => l.CountAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(500);

        mockPrimordialNameGenerator.Setup(g => g.GenerateLexeme(It.IsAny<SemanticField>(), It.IsAny<Random>()))
            .Returns(new PrimordialLexeme());

        mockVoronoiSubdivider.Setup(v => v.Subdivide(
            It.IsAny<Region>(),
            It.IsAny<int>(),
            It.IsAny<SubdivisionParams>(),
            It.IsAny<Random>()))
            .Returns(new SubdivisionResult
            {
                ChildRegions = new System.Collections.Generic.List<Region>(),
                VoronoiMappings = new System.Collections.Generic.List<RegionVoronoiMapping>(),
                UpdatedParent = new Region()
            });

        // Create pipeline
        var genesisEmitter = new GenesisEmitter(mockEventStore.Object, mockWorldRepository.Object);
        var spatialBootstrapper = new SpatialBootstrapper(
            mockVoronoiSubdivider.Object,
            mockRegionRepository.Object,
            mockEventStore.Object);

        var physicalBootstrapper = new PhysicalBootstrapper(
            mockHeightfieldService.Object,
            mockEventStore.Object);

        var primordialBootstrapper = new PrimordialBootstrapper(
            mockPrimordialNameGenerator.Object,
            mockPrimordialLexemeRepository.Object,
            mockEventStore.Object);

        var worldValidator = new WorldValidator(
            mockEventStore.Object,
            mockRegionRepository.Object,
            mockHeightfieldService.Object,
            mockPrimordialLexemeRepository.Object);

        var pipeline = new WorldCreationPipeline(
            genesisEmitter,
            spatialBootstrapper,
            physicalBootstrapper,
            primordialBootstrapper,
            worldValidator,
            mockRegionRepository.Object);

        // Act
        var result = await pipeline.CreateWorldAsync(config, CancellationToken.None);

        // Assert
        Assert.True(result.Success);
        Assert.NotEmpty(result.WorldId);
        Assert.Equal(5, result.StageResults.Count); // Genesis, Spatial, Physical, Primordial, Validation
        Assert.Contains("Genesis", result.StageResults.Keys);
        Assert.Contains("Spatial Bootstrap", result.StageResults.Keys);
        Assert.Contains("Physical Bootstrap", result.StageResults.Keys);
        Assert.Contains("Primordial Bootstrap", result.StageResults.Keys);
        Assert.Contains("Validation", result.StageResults.Keys);
    }

    [Fact]
    public async Task ValidateWorldAsync_Should_ReturnValidationResult()
    {
        // Arrange
        var worldId = "test_world";

        var mockEventStore = new Mock<IEventStore>();
        var mockRegionRepository = new Mock<IRegionRepository>();
        var mockHeightfieldService = new Mock<IHeightfieldService>();
        var mockPrimordialLexemeRepository = new Mock<IPrimordialLexemeRepository>();

        mockEventStore.Setup(e => e.VerifyIntegrity(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        mockEventStore.Setup(e => e.GetLastEvent(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WorldEvent { EventType = Rfc020EventTypes.World.Genesis });

        mockRegionRepository.Setup(r => r.GetAllAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new System.Collections.Generic.List<Region> { new Region() });

        mockHeightfieldService.Setup(h => h.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        mockPrimordialLexemeRepository.Setup(l => l.CountAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(500);

        var validator = new WorldValidator(
            mockEventStore.Object,
            mockRegionRepository.Object,
            mockHeightfieldService.Object,
            mockPrimordialLexemeRepository.Object);

        // Act
        var result = await validator.ValidateAsync(worldId, CancellationToken.None);

        // Assert
        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }
}
