using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Events;
using SimWorld.Geology.Abstractions;
using SimWorld.Species.Abstractions;
using SimWorld.Culture.Abstractions;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Primordial;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;
using SimWorld.Core.Services;
using SimWorld.Core.Services.WorldCreation;
using SimWorld.Text;
using SimWorld.WorldCreation;
using Xunit;

using SpeciesEntity = SimWorld.Species.Abstractions.Species;
using CultureEntity = SimWorld.Culture.Abstractions.Culture;
using SettlementAggregateEntity = SimWorld.Settlement.Settlement;

namespace SimWorld.Tests.Unit.WorldCreation;

public class GenesisSmokeTests
{
    [Fact]
    public async Task Genesis_Emits_WorldId_And_Event()
    {
        var config = WorldPresets.EarthLike("SmokeTestWorld", 1234);

        var recordedEvents = new List<WorldEvent>();

        var eventStore = new Mock<IEventStore>();
        eventStore
            .Setup(e => e.AppendEvent(It.IsAny<WorldEvent>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((WorldEvent ev, CancellationToken _) =>
            {
                var updated = ev with
                {
                    Hash = string.IsNullOrEmpty(ev.Hash) ? "hash" : ev.Hash,
                    PreviousHash = ev.PreviousHash
                };

                recordedEvents.Add(updated);
                return updated;
            });

        var worlds = new Mock<IWorldRepository>();
        worlds
            .Setup(w => w.Create(It.IsAny<World>(), It.IsAny<CancellationToken>()))
            .Returns((World world, CancellationToken _) => Task.FromResult(world));

        var genesis = new GenesisEmitter(eventStore.Object, worlds.Object);

        var worldId = await genesis.EmitGenesisAsync(config, CancellationToken.None);

        Assert.False(string.IsNullOrWhiteSpace(worldId));
        Assert.NotEmpty(recordedEvents);
    }
}

public class CultureSmokeTests
{
    [Fact]
    public async Task Culture_Seed_Creates_Cultures_And_Settlements()
    {
        var config = WorldPresets.EarthLike("SmokeTestWorld", 1234);
        var worldId = "world_culture_smoke";

        var recordedEvents = new List<WorldEvent>();
        var createdCultures = new List<CultureEntity>();
        var createdSettlements = new List<SettlementAggregateEntity>();

        var eventStore = CreateRecordingEventStore(recordedEvents);
        var cultureRepository = CreateCultureRepository(createdCultures);
        var settlementRepository = CreateSettlementRepository(createdSettlements);
        var regionRepository = CreateSingleRegionRepository(worldId);
        var languageRepository = new Mock<ILanguageRepository>();

        var seeder = CreateCultureSeeder(
            cultureRepository.Object,
            settlementRepository.Object,
            languageRepository.Object,
            regionRepository.Object,
            eventStore.Object);

        var result = await seeder.SeedInitialCulturesAsync(worldId, config, CancellationToken.None);

        Assert.True(result.CultureCount > 0);
        Assert.True(result.SettlementCount >= result.CultureCount);
        Assert.NotEmpty(createdCultures);
        Assert.NotEmpty(createdSettlements);
        Assert.Contains(recordedEvents, e => e.EventType == "CultureFounded");
        Assert.Contains(recordedEvents, e => e.EventType == "SettlementFounded");
    }

    private static Mock<IEventStore> CreateRecordingEventStore(List<WorldEvent> recordedEvents)
    {
        var eventStore = new Mock<IEventStore>();
        eventStore
            .Setup(e => e.AppendEvent(It.IsAny<WorldEvent>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((WorldEvent ev, CancellationToken _) =>
            {
                var updated = ev with
                {
                    Hash = string.IsNullOrEmpty(ev.Hash) ? "hash" : ev.Hash,
                    PreviousHash = ev.PreviousHash
                };

                recordedEvents.Add(updated);
                return updated;
            });
        return eventStore;
    }

    private static Mock<ICultureRepository> CreateCultureRepository(List<CultureEntity> createdCultures)
    {
        var cultureRepository = new Mock<ICultureRepository>();
        cultureRepository
            .Setup(r => r.CreateAsync(It.IsAny<CultureEntity>(), It.IsAny<CancellationToken>()))
            .Callback<CultureEntity, CancellationToken>((c, _) => createdCultures.Add(c))
            .Returns((CultureEntity c, CancellationToken _) => Task.FromResult(c));
        return cultureRepository;
    }

    private static Mock<SimWorld.Settlement.ISettlementRepository> CreateSettlementRepository(List<SettlementAggregateEntity> createdSettlements)
    {
        var settlementRepository = new Mock<SimWorld.Settlement.ISettlementRepository>();
        settlementRepository
            .Setup(r => r.CreateAsync(It.IsAny<SettlementAggregateEntity>(), It.IsAny<CancellationToken>()))
            .Callback<SettlementAggregateEntity, CancellationToken>((s, _) => createdSettlements.Add(s))
            .ReturnsAsync((SettlementAggregateEntity s, CancellationToken _) => s);
        return settlementRepository;
    }

    private static Mock<IRegionRepository> CreateSingleRegionRepository(string worldId)
    {
        var regions = new List<Region> { CreateSingleRegion(worldId) };

        var regionRepository = new Mock<IRegionRepository>();
        regionRepository
            .Setup(r => r.GetByWorldIdAsync(worldId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(regions);

        return regionRepository;
    }

    private static Region CreateSingleRegion(string worldId)
    {
        return new Region
        {
            Id = RegionId.Create(worldId, 0),
            WorldId = worldId,
            Level = 0,
            ParentId = null,
            ChildIds = Array.Empty<RegionId>(),
            NeighborIds = Array.Empty<RegionId>(),
            Site = new Point2(0, 0),
            Vertices = Array.Empty<Point2>(),
            Area = new CanonicalArea(1_000_000.0),
            VoronoiCellIds = null,
            FormedTick = new CanonicalTick(1),
            DissolvedTick = null,
            Status = RegionStatus.Active,
            Type = RegionType.TectonicPlate,
            Biome = null,
            SchemaVersion = 1
        };
    }

    private static CultureSeeder CreateCultureSeeder(
        ICultureRepository cultureRepository,
        SimWorld.Settlement.ISettlementRepository settlementRepository,
        ILanguageRepository languageRepository,
        IRegionRepository regionRepository,
        IEventStore eventStore)
    {
        return new CultureSeeder(
            cultureRepository,
            settlementRepository,
            languageRepository,
            regionRepository,
            eventStore);
    }
}

public class SpatialSmokeTests
{
    [Fact]
    public async Task Spatial_Bootstrap_Completes_With_Subdivider_Stub()
    {
        var config = WorldPresets.EarthLike("SmokeTestWorld", 1234);
        var worldId = "world_spatial_smoke";

        var eventStore = new Mock<IEventStore>();
        eventStore
            .Setup(e => e.AppendEvent(It.IsAny<WorldEvent>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((WorldEvent ev, CancellationToken _) =>
            {
                var updated = ev with
                {
                    Hash = string.IsNullOrEmpty(ev.Hash) ? "hash" : ev.Hash,
                    PreviousHash = ev.PreviousHash
                };

                return updated;
            });

        var savedRegions = new List<Region>();

        var regions = new Mock<IRegionRepository>();
        regions
            .Setup(r => r.SaveAsync(It.IsAny<Region>(), It.IsAny<CancellationToken>()))
            .Callback<Region, CancellationToken>((region, _) => savedRegions.Add(region))
            .Returns(Task.CompletedTask);

        var subdivider = new Mock<IHierarchicalVoronoiSubdivider>();
        subdivider
            .Setup(s => s.Subdivide(
                It.IsAny<Region>(),
                It.IsAny<int>(),
                It.IsAny<SubdivisionParams>(),
                It.IsAny<Random>()))
            .Returns((Region parent, int _, SubdivisionParams _, Random _) =>
                new SubdivisionResult
                {
                    ChildRegions = new List<Region>(),
                    VoronoiMappings = new List<RegionVoronoiMapping>(),
                    UpdatedParent = parent
                });

        var spatial = new SpatialBootstrapper(
            subdivider.Object,
            regions.Object,
            eventStore.Object);

        var result = await spatial.BootstrapAsync(worldId, config, CancellationToken.None);

        Assert.NotNull(result);
    }
}

public class PhysicalSmokeTests
{
    [Fact]
    public async Task Physical_Procedural_TerrainSourceSet_Emitted()
    {
        var config = WorldPresets.EarthLike("SmokeTestWorld", 1234);
        var worldId = "world_physical_smoke";

        var recordedEvents = new List<WorldEvent>();

        var eventStore = new Mock<IEventStore>();
        eventStore
            .Setup(e => e.AppendEvent(It.IsAny<WorldEvent>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((WorldEvent ev, CancellationToken _) =>
            {
                var updated = ev with
                {
                    Hash = string.IsNullOrEmpty(ev.Hash) ? "hash" : ev.Hash,
                    PreviousHash = ev.PreviousHash
                };

                recordedEvents.Add(updated);
                return updated;
            });

        var heightfieldService = new Mock<IHeightfieldService>();
        heightfieldService
            .Setup(h => h.CreateEmpty(It.IsAny<CanonicalExtent>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CanonicalExtent extent, int resolution, CancellationToken _) =>
                new Heightfield
                {
                    WorldId = worldId,
                    Resolution = resolution,
                    Heights = new double[resolution, resolution],
                    Checksum = "initial",
                    Extent = extent
                });

        heightfieldService
            .Setup(h => h.ApplyPerlinNoise(
                It.IsAny<Heightfield>(),
                It.IsAny<int>(),
                It.IsAny<double>(),
                It.IsAny<double>(),
                It.IsAny<long>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        heightfieldService
            .Setup(h => h.FillRegion(
                It.IsAny<Heightfield>(),
                It.IsAny<Region>(),
                It.IsAny<double>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        heightfieldService
            .Setup(h => h.ComputeChecksum(It.IsAny<Heightfield>()))
            .Returns("checksum");

        var terrainKeyframes = new Mock<ITerrainKeyframeService>();

        var physical = new PhysicalBootstrapper(
            heightfieldService.Object,
            eventStore.Object,
            terrainKeyframes.Object);

        var regions = Array.Empty<Region>();

        var result = await physical.BootstrapAsync(worldId, config, regions, CancellationToken.None);

        Assert.NotNull(result);
        Assert.NotEmpty(recordedEvents);
    }
}

public class PrimordialSmokeTests
{
    [Fact]
    public async Task Primordial_Bootstrap_Creates_Lexemes_And_Event()
    {
        var baseConfig = WorldPresets.EarthLike("SmokeTestWorld", 1234);
        var config = baseConfig with { PrimordialLexemeCount = 50 };

        var recordedEvents = new List<WorldEvent>();

        var eventStore = new Mock<IEventStore>();
        eventStore
            .Setup(e => e.AppendEvent(It.IsAny<WorldEvent>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((WorldEvent ev, CancellationToken _) =>
            {
                var updated = ev with
                {
                    Hash = string.IsNullOrEmpty(ev.Hash) ? "hash" : ev.Hash,
                    PreviousHash = ev.PreviousHash
                };

                recordedEvents.Add(updated);
                return updated;
            });

        var createdLexemes = new List<PrimordialLexeme>();

        var lexemeRepository = new Mock<IPrimordialLexemeRepository>();
        lexemeRepository
            .Setup(r => r.CreateManyAsync(It.IsAny<IReadOnlyList<PrimordialLexeme>>()))
            .ReturnsAsync((IReadOnlyList<PrimordialLexeme> batch) =>
            {
                createdLexemes.AddRange(batch);
                return batch;
            });

        var nameGenerator = new Mock<IPrimordialNameGenerator>();
        nameGenerator
            .Setup(g => g.GenerateLexeme(It.IsAny<SemanticField>(), It.IsAny<Random>()))
            .Returns((SemanticField field, Random _) => new PrimordialLexeme
            {
                Id = Guid.NewGuid().ToString("N"),
                TrueForm = $"lex_{field}",
                Meaning = field.ToString(),
                Field = field,
                CreatedTick = 0,
                CompoundOf = null
            });

        var bootstrapper = new PrimordialBootstrapper(
            nameGenerator.Object,
            lexemeRepository.Object,
            eventStore.Object);

        var result = await bootstrapper.BootstrapAsync(
            "world_primordial_smoke",
            config,
            CancellationToken.None);

        Assert.True(result.LexemeCount >= config.PrimordialLexemeCount);
        Assert.NotEmpty(createdLexemes);
        Assert.Contains(recordedEvents, e => e.EventType == Rfc020EventTypes.LanguageEvents.PrimordialVocabularyCreated);
    }
}

public class SpeciesSmokeTests
{
    [Fact]
    public async Task Species_Seed_Creates_Species_And_SpeciationEvents()
    {
        var config = WorldPresets.EarthLike("SmokeTestWorld", 1234);
        var worldId = "world_species_smoke";

        var recordedEvents = new List<WorldEvent>();
        var createdSpecies = new List<SpeciesEntity>();

        var eventStore = CreateRecordingEventStore(recordedEvents);
        var speciesRepository = CreateSpeciesRepository(createdSpecies);
        var regionRepository = CreateSingleRegionRepository(worldId);
        var worldGenerationService = CreateWorldGenerationService();
        var nameGenerator = new Mock<IPrimordialNameGenerator>();

        var seeder = CreateSpeciesSeeder(
            worldGenerationService,
            speciesRepository.Object,
            regionRepository.Object,
            eventStore.Object,
            nameGenerator.Object);

        var result = await seeder.SeedInitialSpeciesAsync(worldId, config, CancellationToken.None);

        Assert.True(result.SpeciesCount > 0);
        Assert.NotEmpty(createdSpecies);
        Assert.Contains(recordedEvents, e => e.EventType == "Speciation");
    }

    private static Mock<IEventStore> CreateRecordingEventStore(List<WorldEvent> recordedEvents)
    {
        var eventStore = new Mock<IEventStore>();
        eventStore
            .Setup(e => e.AppendEvent(It.IsAny<WorldEvent>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((WorldEvent ev, CancellationToken _) =>
            {
                var updated = ev with
                {
                    Hash = string.IsNullOrEmpty(ev.Hash) ? "hash" : ev.Hash,
                    PreviousHash = ev.PreviousHash
                };

                recordedEvents.Add(updated);
                return updated;
            });
        return eventStore;
    }

    private static Mock<IRegionRepository> CreateSingleRegionRepository(string worldId)
    {
        var regions = new List<Region> { CreateSingleRegion(worldId) };

        var regionRepository = new Mock<IRegionRepository>();
        regionRepository
            .Setup(r => r.GetByWorldIdAsync(worldId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(regions);

        return regionRepository;
    }

    private static Region CreateSingleRegion(string worldId)
    {
        return new Region
        {
            Id = RegionId.Create(worldId, 0),
            WorldId = worldId,
            Level = 0,
            ParentId = null,
            ChildIds = Array.Empty<RegionId>(),
            NeighborIds = Array.Empty<RegionId>(),
            Site = new Point2(0, 0),
            Vertices = Array.Empty<Point2>(),
            Area = new CanonicalArea(1_000_000.0),
            VoronoiCellIds = null,
            FormedTick = new CanonicalTick(1),
            DissolvedTick = null,
            Status = RegionStatus.Active,
            Type = RegionType.TectonicPlate,
            Biome = null,
            SchemaVersion = 1
        };
    }

    private static Mock<ISpeciesRepository> CreateSpeciesRepository(List<SpeciesEntity> createdSpecies)
    {
        var speciesRepository = new Mock<ISpeciesRepository>();
        speciesRepository
            .Setup(r => r.CreateAsync(It.IsAny<SpeciesEntity>(), It.IsAny<CancellationToken>()))
            .Callback<SpeciesEntity, CancellationToken>((s, _) => createdSpecies.Add(s))
            .Returns(Task.CompletedTask);
        return speciesRepository;
    }

    private static WorldGenerationService CreateWorldGenerationService()
    {
        var fieldNamingService = new StubFieldNamingService();
        var primordialWorldNamingService = new PrimordialWorldNamingService(fieldNamingService);
        return new WorldGenerationService(primordialWorldNamingService);
    }

    private static SpeciesSeeder CreateSpeciesSeeder(
        WorldGenerationService worldGenerationService,
        ISpeciesRepository speciesRepository,
        IRegionRepository regionRepository,
        IEventStore eventStore,
        IPrimordialNameGenerator nameGenerator)
    {
        return new SpeciesSeeder(
            worldGenerationService,
            speciesRepository,
            regionRepository,
            eventStore,
            nameGenerator);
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
