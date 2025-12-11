using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Events;
using SimWorld.Geology.Abstractions;
using SimWorld.Abstractions.Primordial;
using SimWorld.Abstractions.Space;
using SimWorld.Time.Primitives;
using SimWorld.Abstractions.Biology;
using SimWorld.Culture.Abstractions;
using SimWorld.Language.Abstractions;
using SimWorld.WorldCreation;
using SimWorld.Core.Services;
using SimWorld.Core.Services.WorldCreation;
using SimWorld.Text;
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
        mockEventStore
            .Setup(e => e.AppendEvent(It.IsAny<WorldEvent>(), It.IsAny<CancellationToken>()))
            .Returns<WorldEvent, CancellationToken>((ev, _) => Task.FromResult(ev));

        mockWorldRepository
            .Setup(w => w.Create(It.IsAny<World>(), It.IsAny<CancellationToken>()))
            .Returns<World, CancellationToken>((world, _) => Task.FromResult(world));

        mockRegionRepository
            .Setup(r => r.GetByWorldIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new System.Collections.Generic.List<Region>());

        mockHeightfieldService.Setup(h => h.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        mockPrimordialLexemeRepository
            .Setup(l => l.CountAsync())
            .ReturnsAsync(500);

        mockPrimordialNameGenerator
            .Setup(g => g.GenerateLexeme(It.IsAny<SemanticField>(), It.IsAny<Random>()))
            .Returns<SemanticField, Random>((field, _) => new PrimordialLexeme
            {
                Id = $"lex_{field}_test",
                TrueForm = $"prim_{field}",
                Meaning = field.ToString(),
                Field = field,
                CreatedTick = 0
            });

        mockVoronoiSubdivider.Setup(v => v.Subdivide(
            It.IsAny<Region>(),
            It.IsAny<int>(),
            It.IsAny<SubdivisionParams>(),
            It.IsAny<Random>()))
            .Returns(new SubdivisionResult
            {
                ChildRegions = new System.Collections.Generic.List<Region>(),
                VoronoiMappings = new System.Collections.Generic.List<RegionVoronoiMapping>(),
                UpdatedParent = new Region
                {
                    Id = RegionId.Create("test_world", 0),
                    WorldId = "test_world",
                    Level = 0,
                    ParentId = null,
                    ChildIds = Array.Empty<RegionId>(),
                    NeighborIds = Array.Empty<RegionId>(),
                    Site = new Point2(0, 0),
                    Vertices = Array.Empty<Point2>(),
                    Area = new CanonicalArea(1_000_000),
                    VoronoiCellIds = null,
                    FormedTick = new CanonicalTick(0),
                    DissolvedTick = null,
                    Status = RegionStatus.Active,
                    Type = RegionType.TectonicPlate,
                    Biome = null,
                    SchemaVersion = 1
                }
            });

        // Create pipeline
        var genesisEmitter = new GenesisEmitter(mockEventStore.Object, mockWorldRepository.Object);
        var spatialBootstrapper = new SpatialBootstrapper(
            mockVoronoiSubdivider.Object,
            mockRegionRepository.Object,
            mockEventStore.Object);

        var mockTerrainKeyframes = new Mock<ITerrainKeyframeService>();

        var physicalBootstrapper = new PhysicalBootstrapper(
            mockHeightfieldService.Object,
            mockEventStore.Object,
            mockTerrainKeyframes.Object);

        var primordialBootstrapper = new PrimordialBootstrapper(
            mockPrimordialNameGenerator.Object,
            mockPrimordialLexemeRepository.Object,
            mockEventStore.Object);

        // WorldValidator has its own focused tests; for pipeline we just need a stub implementation
        var mockValidator = new Mock<SimWorld.Core.Services.WorldCreation.WorldValidator>(
            mockEventStore.Object,
            mockRegionRepository.Object,
            mockHeightfieldService.Object,
            mockPrimordialLexemeRepository.Object)
        { CallBase = true };

        mockValidator
            .Setup(v => v.ValidateAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string wId, CancellationToken _) => new WorldValidationResult
            {
                WorldId = wId,
                IsReady = true,
                Errors = Array.Empty<string>(),
                Warnings = Array.Empty<string>()
            });

        var pipeline = new WorldCreationPipeline(
            genesisEmitter,
            spatialBootstrapper,
            physicalBootstrapper,
            primordialBootstrapper,
            new SpeciesSeeder(
                new WorldGenerationService(new PrimordialWorldNamingService(new StubFieldNamingService())),
                Mock.Of<ISpeciesRepository>(),
                mockRegionRepository.Object,
                mockEventStore.Object,
                mockPrimordialNameGenerator.Object),
            new CultureSeeder(
                Mock.Of<ICultureRepository>(),
                Mock.Of<SimWorld.Settlement.ISettlementRepository>(),
                Mock.Of<ILanguageRepository>(),
                mockRegionRepository.Object,
                mockEventStore.Object),
            mockValidator.Object,
            mockRegionRepository.Object);

        // Act
        var result = await pipeline.CreateWorldAsync(config, CancellationToken.None);

        // Assert
        Assert.True(result.Success);
        Assert.NotEmpty(result.WorldId);

        // Genesis, Spatial, Physical, Primordial, Species, Culture, Validation
        Assert.Equal(7, result.StageResults.Count);
        Assert.Contains(WorldCreationStage.Genesis, result.StageResults.Keys);
        Assert.Contains(WorldCreationStage.SpatialBootstrap, result.StageResults.Keys);
        Assert.Contains(WorldCreationStage.PhysicalBootstrap, result.StageResults.Keys);
        Assert.Contains(WorldCreationStage.PrimordialBootstrap, result.StageResults.Keys);
        Assert.Contains(WorldCreationStage.SpeciesSeeds, result.StageResults.Keys);
        Assert.Contains(WorldCreationStage.CultureSeeds, result.StageResults.Keys);
        Assert.Contains(WorldCreationStage.Validation, result.StageResults.Keys);
    }

    private sealed class StubFieldNamingService : IPrimordialFieldNamingService
    {
        public Task<PrimordialNameResult> ComposeCanonicalPrimordialNameAsync(
            string worldId,
            SemanticField field,
            IReadOnlyList<string> modifiers,
            CancellationToken cancellationToken = default)
        {
            var result = new PrimordialNameResult
            {
                TrueForm = $"prim_{field}",
                Meaning = field.ToString(),
                PrimaryField = field,
                Components = Array.Empty<string>(),
                ExpansionResult = null
            };

            return Task.FromResult(result);
        }
    }
}
