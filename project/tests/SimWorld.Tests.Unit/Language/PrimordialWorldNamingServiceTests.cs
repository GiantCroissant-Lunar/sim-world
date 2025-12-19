using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Species.Abstractions;
using SimWorld.Language.Primordial;
using SimWorld.Spatial.Abstractions;
using SimWorld.Core.Services;
using SimWorld.Text;
using Plate.TimeDete.Time.Primitives;
using Xunit;

namespace SimWorld.Tests.Unit.Language;

public sealed class PrimordialWorldNamingServiceTests
{
    [Fact]
    public async Task CreateTerrainFeatureAsync_UsesExpectedFieldAndModifiers()
    {
        var naming = new RecordingNamingService();
        var service = new PrimordialWorldNamingService(naming);

        var worldId = "world_terrain";
        var id = "terrain_1";
        var formedTick = new CanonicalTick(10);
        var position2 = new Point2D<CanonicalLength>(new CanonicalLength(1.0), new CanonicalLength(2.0));
        var elevation2 = new CanonicalLength(10.0);

        var feature = await service.CreateTerrainFeatureAsync(
            worldId,
            id,
            SimWorld.Spatial.Abstractions.TerrainType.Mountain,
            formedTick,
            position2,
            elevation2,
            hasRiver: true,
            isVolcanic: true,
            isCoastal: false);

        Assert.Equal(id, feature.Id);
        Assert.Equal(SimWorld.Spatial.Abstractions.TerrainType.Mountain, feature.Type);
        Assert.Equal(formedTick, feature.FormedTick);
        Assert.Equal(position2, feature.Position);
        Assert.Equal(elevation2, feature.Elevation);
        Assert.Equal(RecordingNamingService.TrueForm, feature.PrimordialName);
        Assert.Equal(RecordingNamingService.Meaning, feature.Meaning);

        Assert.Equal(worldId, naming.LastWorldId);
        Assert.Equal(SemanticField.Mountain, naming.LastField);
        Assert.NotNull(naming.LastModifiers);
        Assert.Contains("high", naming.LastModifiers!);
        Assert.Contains("water", naming.LastModifiers!);
        Assert.Contains("fire", naming.LastModifiers!);
    }

    [Fact]
    public async Task CreateSpeciesAsync_UsesExpectedFieldAndModifiers()
    {
        var naming = new RecordingNamingService();
        var service = new PrimordialWorldNamingService(naming);

        var worldId = "world_species";
        var id = "species_1";
        var tick = new CanonicalTick(5);
        var characteristics = new SpeciesCharacteristics();
        var behavior = new SpeciesBehavior();
        var habitats = new List<string> { "forest" };

        var species = await service.CreateSpeciesAsync(
            worldId,
            id,
            SpeciesType.Bird,
            tick,
            characteristics,
            behavior,
            habitats,
            isIntelligent: true,
            canFly: true,
            isAquatic: false);

        Assert.Equal(id, species.Id);
        Assert.Equal(tick, species.EmergenceTick);
        Assert.Equal(RecordingNamingService.TrueForm, species.PrimordialName);
        Assert.Equal(RecordingNamingService.Meaning, species.Meaning);
        Assert.True(species.IsIntelligent);
        Assert.Equal(habitats, species.PreferredHabitats);

        Assert.Equal(worldId, naming.LastWorldId);
        Assert.Equal(SemanticField.Bird, naming.LastField);
        Assert.NotNull(naming.LastModifiers);
        Assert.Contains("wise", naming.LastModifiers!);
        Assert.Contains("sky", naming.LastModifiers!);
        Assert.DoesNotContain("water", naming.LastModifiers!);
    }

    private sealed class RecordingNamingService : IPrimordialFieldNamingService
    {
        public const string TrueForm = "primordial-name";
        public const string Meaning = "primordial-meaning";

        public string? LastWorldId { get; private set; }
        public SemanticField? LastField { get; private set; }
        public IReadOnlyList<string>? LastModifiers { get; private set; }

        public Task<PrimordialNameResult> ComposeCanonicalPrimordialNameAsync(
            string worldId,
            SemanticField field,
            IReadOnlyList<string> modifiers,
            CancellationToken cancellationToken = default)
        {
            LastWorldId = worldId;
            LastField = field;
            LastModifiers = modifiers;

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
