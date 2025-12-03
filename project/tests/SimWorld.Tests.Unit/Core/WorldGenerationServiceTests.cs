using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Biology;
using SimWorld.Abstractions.Primordial;
using SimWorld.Abstractions.Space;
using SimWorld.Abstractions.Time;
using SimWorld.Core.Services;
using SimWorld.Core.Utilities;
using SimWorld.Text;
using SpaceTerrainType = SimWorld.Abstractions.Space.TerrainType;
using Xunit;

namespace SimWorld.Tests.Unit.Core;

public sealed class WorldGenerationServiceTests
{
    [Fact]
    public async Task GenerateTerrainFeatureAsync_UsesRegionGeometryAndPrimordialNaming()
    {
        var namingService = new RecordingFieldNamingService();
        var primordialWorldNaming = new PrimordialWorldNamingService(namingService);
        var service = new WorldGenerationService(primordialWorldNaming);

        var worldId = "world_terrain";
        var cell = new BuildWorldBridge.BuildWorldVoronoiCell(
            "001",
            new BuildWorldBridge.BuildWorldPoint2D(1.5, 2.5),
            new List<BuildWorldBridge.BuildWorldPoint2D>
            {
                new(0, 0),
                new(2, 0),
                new(0, 2)
            },
            Area: 2.0,
            Level: 0,
            ParentId: null);

        var formedTick = new CanonicalTick(10);
        var elevation = new CanonicalLength(5.0);

        var feature = await service.GenerateTerrainFeatureAsync(
            worldId,
            cell,
            SpaceTerrainType.Mountain,
            formedTick,
            elevation,
            hasRiver: true,
            isVolcanic: false,
            isCoastal: false,
            cancellationToken: CancellationToken.None);

        Assert.Equal($"region_{worldId}_{cell.HierarchicalId}", feature.Id);
        Assert.Equal(SpaceTerrainType.Mountain, feature.Type);
        Assert.Equal(formedTick, feature.FormedTick);
        Assert.Equal(1.5, feature.Position.X.Value);
        Assert.Equal(2.5, feature.Position.Y.Value);
        Assert.Equal(elevation, feature.Elevation);
        Assert.Equal(RecordingFieldNamingService.TrueForm, feature.PrimordialName);
        Assert.Equal(RecordingFieldNamingService.Meaning, feature.Meaning);
        Assert.NotNull(feature.Area);
        Assert.Equal<CanonicalArea>(new CanonicalArea(2.0), feature.Area!.Value);

        Assert.Equal(worldId, namingService.LastWorldId);
    }

    [Fact]
    public async Task GenerateTerrainFeaturesAsync_CreatesFeaturePerCell()
    {
        var namingService = new RecordingFieldNamingService();
        var primordialWorldNaming = new PrimordialWorldNamingService(namingService);
        var service = new WorldGenerationService(primordialWorldNaming);

        var worldId = "world_multi";
        var cells = new List<BuildWorldBridge.BuildWorldVoronoiCell>
        {
            new(
                "a",
                new BuildWorldBridge.BuildWorldPoint2D(0, 0),
                new List<BuildWorldBridge.BuildWorldPoint2D>
                {
                    new(0, 0),
                    new(1, 0),
                    new(0, 1)
                },
                Area: 0.5,
                Level: 0,
                ParentId: null),
            new(
                "b",
                new BuildWorldBridge.BuildWorldPoint2D(10, 10),
                new List<BuildWorldBridge.BuildWorldPoint2D>
                {
                    new(10, 10),
                    new(11, 10),
                    new(10, 11)
                },
                Area: 0.5,
                Level: 0,
                ParentId: null)
        };

        var formedTick = new CanonicalTick(20);

        var features = await service.GenerateTerrainFeaturesAsync(
            worldId,
            cells,
            cell => new TerrainCellClassification(
                SpaceTerrainType.Plain,
                new CanonicalLength(1.0),
                HasRiver: false,
                IsVolcanic: false,
                IsCoastal: false),
            formedTick,
            cancellationToken: CancellationToken.None);

        Assert.Equal(2, features.Count);
        Assert.Collection(
            features,
            f => Assert.Equal($"region_{worldId}_a", f.Id),
            f => Assert.Equal($"region_{worldId}_b", f.Id));

        Assert.Equal(2, namingService.CallCount);
    }

    [Fact]
    public async Task GenerateSpeciesAsync_CreatesSpeciesWithPrimordialNaming()
    {
        var namingService = new RecordingFieldNamingService();
        var primordialWorldNaming = new PrimordialWorldNamingService(namingService);
        var service = new WorldGenerationService(primordialWorldNaming);

        var worldId = "world_species";
        var request = new SpeciesGenerationRequest(
            Id: "species_1",
            Type: SimWorld.Abstractions.Primordial.SpeciesType.Bird,
            Characteristics: new SpeciesCharacteristics(),
            Behavior: new SpeciesBehavior(),
            PreferredHabitats: new[] { "forest" },
            IsIntelligent: true,
            CanFly: true,
            IsAquatic: false);

        var tick = new CanonicalTick(5);

        var species = await service.GenerateSpeciesAsync(
            worldId,
            request,
            tick,
            cancellationToken: CancellationToken.None);

        Assert.Equal(request.Id, species.Id);
        Assert.Equal(tick, species.EmergenceTick);
        Assert.Equal(RecordingFieldNamingService.TrueForm, species.PrimordialName);
        Assert.Equal(RecordingFieldNamingService.Meaning, species.Meaning);
        Assert.True(species.IsIntelligent);
        Assert.Equal(request.PreferredHabitats, species.PreferredHabitats);
    }

    [Fact]
    public async Task GenerateSpeciesAsync_MultipleRequests_CreatesSpeciesPerRequest()
    {
        var namingService = new RecordingFieldNamingService();
        var primordialWorldNaming = new PrimordialWorldNamingService(namingService);
        var service = new WorldGenerationService(primordialWorldNaming);

        var worldId = "world_species_multi";
        var requests = new List<SpeciesGenerationRequest>
        {
            new(
                Id: "s1",
                Type: SimWorld.Abstractions.Primordial.SpeciesType.Mammal,
                Characteristics: new SpeciesCharacteristics(),
                Behavior: new SpeciesBehavior(),
                PreferredHabitats: new[] { "plains" },
                IsIntelligent: false,
                CanFly: false,
                IsAquatic: false),
            new(
                Id: "s2",
                Type: SimWorld.Abstractions.Primordial.SpeciesType.Fish,
                Characteristics: new SpeciesCharacteristics(),
                Behavior: new SpeciesBehavior(),
                PreferredHabitats: new[] { "ocean" },
                IsIntelligent: false,
                CanFly: false,
                IsAquatic: true)
        };

        var tick = new CanonicalTick(10);

        var speciesList = await service.GenerateSpeciesAsync(
            worldId,
            requests,
            tick,
            cancellationToken: CancellationToken.None);

        Assert.Equal(2, speciesList.Count);
        Assert.Collection(
            speciesList,
            s => Assert.Equal("s1", s.Id),
            s => Assert.Equal("s2", s.Id));
    }

    private sealed class RecordingFieldNamingService : IPrimordialFieldNamingService
    {
        public const string TrueForm = "primordial-name";
        public const string Meaning = "primordial-meaning";

        public string? LastWorldId { get; private set; }
        public SemanticField? LastField { get; private set; }
        public IReadOnlyList<string>? LastModifiers { get; private set; }
        public int CallCount { get; private set; }

        public Task<PrimordialNameResult> ComposeCanonicalPrimordialNameAsync(
            string worldId,
            SemanticField field,
            IReadOnlyList<string> modifiers,
            CancellationToken cancellationToken = default)
        {
            LastWorldId = worldId;
            LastField = field;
            LastModifiers = modifiers;
            CallCount++;

            var seed = new TracerySeed
            {
                WorldId = worldId,
                EntityId = "entity",
                Tick = 0
            };

            var expansion = new TraceryExpansionResult
            {
                Text = TrueForm,
                GrammarId = "primordial",
                GrammarVersion = 1,
                Seed = seed,
                ExpansionTrace = null,
                Error = null
            };

            var result = new PrimordialNameResult
            {
                TrueForm = TrueForm,
                Meaning = Meaning,
                PrimaryField = field,
                Components = Array.Empty<string>(),
                ExpansionResult = expansion
            };

            return Task.FromResult(result);
        }
    }
}
