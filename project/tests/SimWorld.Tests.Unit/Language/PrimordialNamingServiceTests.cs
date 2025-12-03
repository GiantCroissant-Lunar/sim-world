using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions.Primordial;
using SimWorld.Core.Services;
using SimWorld.Text;
using Xunit;

namespace SimWorld.Tests.Unit.Language;

public sealed class PrimordialNamingServiceTests
{
    private const string WorldId = "world-1";

    [Fact]
    public async Task ComposeCanonicalPrimordialNameAsync_UsesCanonicalRootMeaning_WhenRootExists()
    {
        var canonical = new PrimordialLexeme
        {
            Id = "prim_root",
            TrueForm = "root-form",
            Meaning = "canonical-meaning",
            Field = SemanticField.Water,
            CreatedTick = 0,
            CompoundOf = null,
        };

        var trueNameService = new StubTrueNameService(canonical);
        var composer = new RecordingNameComposer();
        var service = new PrimordialNamingService(trueNameService, composer);

        var modifiers = new[] { "high" };

        var result = await service.ComposeCanonicalPrimordialNameAsync(WorldId, SemanticField.Water, modifiers);

        Assert.Equal(canonical.Meaning, result.Meaning);
        Assert.Equal(SemanticField.Water, composer.LastField);
        Assert.Equal(modifiers, composer.LastModifiers);
        Assert.NotNull(composer.LastSeed);

        var seed = composer.LastSeed!.Value;
        Assert.Equal(WorldId, seed.WorldId);
        Assert.Equal(canonical.Id, seed.EntityId);
        Assert.Equal(0L, seed.Tick);
        Assert.Equal("primordial", seed.AdditionalSalt);
    }

    [Fact]
    public async Task ComposeCanonicalPrimordialNameAsync_FallsBackToComposerMeaning_WhenNoRoot()
    {
        var trueNameService = new StubTrueNameService(null);
        var composer = new RecordingNameComposer();
        var service = new PrimordialNamingService(trueNameService, composer);

        var modifiers = Array.Empty<string>();

        var result = await service.ComposeCanonicalPrimordialNameAsync(WorldId, SemanticField.Fire, modifiers);

        Assert.Equal(RecordingNameComposer.ComposerMeaning, result.Meaning);
        Assert.NotNull(composer.LastSeed);

        var seed = composer.LastSeed!.Value;
        Assert.Equal(WorldId, seed.WorldId);
        Assert.Equal("primordial:Fire", seed.EntityId);
    }

    private sealed class StubTrueNameService : IPrimordialTrueNameService
    {
        private readonly PrimordialLexeme? _lexeme;

        public StubTrueNameService(PrimordialLexeme? lexeme)
        {
            _lexeme = lexeme;
        }

        public Task<PrimordialLexeme?> GetCanonicalRootAsync(
            SemanticField field,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_lexeme);
        }
    }

    private sealed class RecordingNameComposer : INameComposer
    {
        public const string ComposerMeaning = "composed-meaning";

        public SemanticField? LastField { get; private set; }
        public IReadOnlyList<string>? LastModifiers { get; private set; }
        public TracerySeed? LastSeed { get; private set; }

        public PrimordialNameResult ComposePrimordialName(
            SemanticField field,
            IReadOnlyList<string> modifiers,
            TracerySeed seed)
        {
            LastField = field;
            LastModifiers = modifiers;
            LastSeed = seed;

            return new PrimordialNameResult
            {
                TrueForm = "tracery-name",
                Meaning = ComposerMeaning,
                PrimaryField = field,
                Components = new[] { "root" },
                ExpansionResult = new TraceryExpansionResult
                {
                    Text = "tracery-name",
                    GrammarId = "primordial",
                    GrammarVersion = 1,
                    Seed = seed,
                    ExpansionTrace = null,
                    Error = null,
                },
            };
        }

        public PrimordialNameResult ComposeTerrainName(TerrainNameContext context, TracerySeed seed)
            => throw new NotImplementedException();

        public PrimordialNameResult ComposeSpeciesName(SpeciesNameContext context, TracerySeed seed)
            => throw new NotImplementedException();

        public CulturalNameResult ComposeCulturalName(
            string primordialName,
            string cultureId,
            ToponymPattern pattern,
            TracerySeed seed)
            => throw new NotImplementedException();
    }
}
