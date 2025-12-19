using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Events;
using SimWorld.Geology.Abstractions;
using SimWorld.Language.Primordial;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;
using SimWorld.Species.Abstractions;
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

        var pipeline = CreatePipeline();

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

    private static WorldCreationPipeline CreatePipeline()
    {
        var eventStore = CreateEventStoreMock();
        var worldRepository = CreateWorldRepositoryMock();
        var regionRepository = CreateRegionRepositoryMock();
        var heightfieldService = CreateHeightfieldServiceMock();
        var primordialLexemeRepository = CreatePrimordialLexemeRepositoryMock();
        var primordialNameGenerator = CreatePrimordialNameGeneratorMock();
        var voronoiSubdivider = CreateVoronoiSubdividerMock();
        var terrainKeyframes = new Mock<ITerrainKeyframeService>();

        var genesisEmitter = CreateGenesisEmitter(eventStore, worldRepository);
        var spatialBootstrapper = CreateSpatialBootstrapper(voronoiSubdivider, regionRepository, eventStore);
        var physicalBootstrapper = CreatePhysicalBootstrapper(heightfieldService, eventStore, terrainKeyframes);
        var primordialBootstrapper = CreatePrimordialBootstrapper(primordialNameGenerator, primordialLexemeRepository, eventStore);
        var speciesSeeder = CreateSpeciesSeeder(regionRepository, eventStore, primordialNameGenerator);
        var cultureSeeder = CreateCultureSeeder(regionRepository, eventStore);
        var validator = CreateValidator(eventStore, regionRepository, heightfieldService, primordialLexemeRepository);

        return new WorldCreationPipeline(
            genesisEmitter,
            spatialBootstrapper,
            physicalBootstrapper,
            primordialBootstrapper,
            speciesSeeder,
            cultureSeeder,
            validator.Object,
            regionRepository.Object);
    }

    private static Mock<IEventStore> CreateEventStoreMock()
    {
        var mock = new Mock<IEventStore>();
        mock
            .Setup(e => e.AppendEvent(It.IsAny<WorldEvent>(), It.IsAny<CancellationToken>()))
            .Returns<WorldEvent, CancellationToken>((ev, _) => Task.FromResult(ev));
        return mock;
    }

    private static Mock<IWorldRepository> CreateWorldRepositoryMock()
    {
        var mock = new Mock<IWorldRepository>();
        mock
            .Setup(w => w.Create(It.IsAny<World>(), It.IsAny<CancellationToken>()))
            .Returns<World, CancellationToken>((world, _) => Task.FromResult(world));
        return mock;
    }

    private static Mock<IRegionRepository> CreateRegionRepositoryMock()
    {
        var mock = new Mock<IRegionRepository>();
        mock
            .Setup(r => r.GetByWorldIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new System.Collections.Generic.List<Region>());
        return mock;
    }

    private static Mock<IHeightfieldService> CreateHeightfieldServiceMock()
    {
        var mock = new Mock<IHeightfieldService>();
        mock
            .Setup(h => h.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        return mock;
    }

    private static Mock<IPrimordialLexemeRepository> CreatePrimordialLexemeRepositoryMock()
    {
        var mock = new Mock<IPrimordialLexemeRepository>();
        mock
            .Setup(l => l.CountAsync())
            .ReturnsAsync(500);
        return mock;
    }

    private static Mock<IPrimordialNameGenerator> CreatePrimordialNameGeneratorMock()
    {
        var mock = new Mock<IPrimordialNameGenerator>();
        mock
            .Setup(g => g.GenerateLexeme(It.IsAny<SemanticField>(), It.IsAny<Random>()))
            .Returns<SemanticField, Random>((field, _) => new PrimordialLexeme
            {
                Id = $"lex_{field}_test",
                TrueForm = $"prim_{field}",
                Meaning = field.ToString(),
                Field = field,
                CreatedTick = 0
            });
        return mock;
    }

    private static Mock<IHierarchicalVoronoiSubdivider> CreateVoronoiSubdividerMock()
    {
        var mock = new Mock<IHierarchicalVoronoiSubdivider>();
        mock
            .Setup(v => v.Subdivide(
                It.IsAny<Region>(),
                It.IsAny<int>(),
                It.IsAny<SubdivisionParams>(),
                It.IsAny<Random>()))
            .Returns(new SubdivisionResult
            {
                ChildRegions = new System.Collections.Generic.List<Region>(),
                VoronoiMappings = new System.Collections.Generic.List<RegionVoronoiMapping>(),
                UpdatedParent = CreateDefaultParentRegion()
            });
        return mock;
    }

    private static Region CreateDefaultParentRegion()
    {
        return new Region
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
        };
    }

    private static GenesisEmitter CreateGenesisEmitter(Mock<IEventStore> eventStore, Mock<IWorldRepository> worldRepository)
    {
        return new GenesisEmitter(eventStore.Object, worldRepository.Object);
    }

    private static SpatialBootstrapper CreateSpatialBootstrapper(
        Mock<IHierarchicalVoronoiSubdivider> voronoiSubdivider,
        Mock<IRegionRepository> regionRepository,
        Mock<IEventStore> eventStore)
    {
        return new SpatialBootstrapper(
            voronoiSubdivider.Object,
            regionRepository.Object,
            eventStore.Object);
    }

    private static PhysicalBootstrapper CreatePhysicalBootstrapper(
        Mock<IHeightfieldService> heightfieldService,
        Mock<IEventStore> eventStore,
        Mock<ITerrainKeyframeService> terrainKeyframes)
    {
        return new PhysicalBootstrapper(
            heightfieldService.Object,
            eventStore.Object,
            terrainKeyframes.Object);
    }

    private static PrimordialBootstrapper CreatePrimordialBootstrapper(
        Mock<IPrimordialNameGenerator> primordialNameGenerator,
        Mock<IPrimordialLexemeRepository> primordialLexemeRepository,
        Mock<IEventStore> eventStore)
    {
        return new PrimordialBootstrapper(
            primordialNameGenerator.Object,
            primordialLexemeRepository.Object,
            eventStore.Object);
    }

    private static SpeciesSeeder CreateSpeciesSeeder(
        Mock<IRegionRepository> regionRepository,
        Mock<IEventStore> eventStore,
        Mock<IPrimordialNameGenerator> primordialNameGenerator)
    {
        return new SpeciesSeeder(
            new WorldGenerationService(new PrimordialWorldNamingService(new StubFieldNamingService())),
            Mock.Of<ISpeciesRepository>(),
            regionRepository.Object,
            eventStore.Object,
            primordialNameGenerator.Object);
    }

    private static CultureSeeder CreateCultureSeeder(
        Mock<IRegionRepository> regionRepository,
        Mock<IEventStore> eventStore)
    {
        return new CultureSeeder(
            Mock.Of<ICultureRepository>(),
            Mock.Of<SimWorld.Settlement.ISettlementRepository>(),
            Mock.Of<ILanguageRepository>(),
            regionRepository.Object,
            eventStore.Object);
    }

    private static Mock<SimWorld.Core.Services.WorldCreation.WorldValidator> CreateValidator(
        Mock<IEventStore> eventStore,
        Mock<IRegionRepository> regionRepository,
        Mock<IHeightfieldService> heightfieldService,
        Mock<IPrimordialLexemeRepository> primordialLexemeRepository)
    {
        var mockValidator = new Mock<SimWorld.Core.Services.WorldCreation.WorldValidator>(
            eventStore.Object,
            regionRepository.Object,
            heightfieldService.Object,
            primordialLexemeRepository.Object)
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

        return mockValidator;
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
                ExpansionResult = new TraceryExpansionResult
                {
                    Text = $"prim_{field}",
                    GrammarId = "stub",
                    GrammarVersion = 1,
                    Seed = new TracerySeed
                    {
                        WorldId = worldId,
                        EntityId = "stub",
                        Tick = 0
                    }
                }
            };

            return Task.FromResult(result);
        }
    }
}
