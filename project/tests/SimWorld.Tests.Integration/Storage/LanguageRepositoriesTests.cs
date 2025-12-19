using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;
using SimWorld.Language.Abstractions.Mapping;
using Plate.TimeDete.Time.Primitives;
using SimWorld.Storage.ArangoDB;
using SimWorld.Storage.ArangoDB.Repositories;
using Xunit;
using LanguageModel = SimWorld.Language.Abstractions.Models.Language;

namespace SimWorld.Tests.Integration.Storage;

[Trait("Category", "Integration")]
public sealed class LanguageRepositoriesTests
{
    private static bool IntegrationEnabled =>
        string.Equals(
            Environment.GetEnvironmentVariable("SIMWORLD_ENABLE_ARANGO_TESTS"),
            "1",
            StringComparison.OrdinalIgnoreCase);

    private static ArangoDbOptions CreateOptions(string? databaseOverride = null)
    {
        var url = Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_URL") ?? "http://localhost:8529";
        var database = databaseOverride
                       ?? Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_DATABASE")
                       ?? "simworld";
        var username = Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_USERNAME") ?? "root";
        var password = Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_PASSWORD") ?? "simworld_dev";

        return new ArangoDbOptions
        {
            Url = url,
            Database = database,
            Username = username,
            Password = password
        };
    }

    private static void EnsureLanguageCollections(ArangoDbContext context)
    {
        _ = LexemeDerivesFromEdgeTypeAnchor;
        _ = OrthFormOfEdgeTypeAnchor;
        _ = GlyphEvolvesFromEdgeTypeAnchor;

        using var db = context.CreateDatabase();

        EnsureCollectionExists(db, "languages");
        EnsureCollectionExists(db, "lexemes");
        EnsureCollectionExists(db, "orth_forms");
        EnsureCollectionExists(db, "glyphs");
        EnsureCollectionExists(db, "lexeme_derives_from");
        EnsureCollectionExists(db, "orthform_of");
        EnsureCollectionExists(db, "glyph_evolves_from");
    }

    private static void EnsureCollectionExists(IArangoDatabase db, string name)
    {
        try
        {
            db.CreateCollection(name);
        }
        catch (ArangoServerException ex)
        {
            // Ignore "already exists" errors; rethrow anything else so tests still fail loudly
            // for genuine connectivity or permission issues.
            if (!ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase)
                && !ex.Message.Contains("duplicate name", StringComparison.OrdinalIgnoreCase))
            {
                throw;
            }
        }
    }

    private static LanguageModel CreateSampleLanguage(string id)
    {
        var phonemes = new PhonemeInventory
        {
            Consonants = new[] { "p", "t" },
            Vowels = new[] { "a", "i" },
            Diphthongs = Array.Empty<string>()
        };

        var templates = new[]
        {
            new SyllableTemplate
            {
                Pattern = "CV",
                Weight = 1.0
            }
        };

        return new LanguageModel
        {
            Id = id,
            Name = "Test Language",
            Family = "TestFamily",
            ParentLanguageId = null,
            BranchTick = CanonicalTick.FromLong(0),
            Phonemes = phonemes,
            SyllableTemplates = templates,
            LexemeIds = Array.Empty<string>(),
            ScriptIds = Array.Empty<string>(),
            CultureId = "culture_test",
            Status = LanguageStatus.Living
        };
    }

    private static Lexeme CreateSampleLexeme(string id, string languageId)
    {
        return new Lexeme
        {
            Id = id,
            LanguageId = languageId,
            Gloss = "river",
            SemanticField = SemanticField.Water,
            PartOfSpeech = PartOfSpeech.Noun,
            AbstractPhonology = "river",
            EtymologyId = null,
            CompoundComponents = null,
            CreatedTick = CanonicalTick.FromLong(0),
            DerivationHistory = Array.Empty<string>(),
            OrthFormIds = Array.Empty<string>(),
            GlyphIds = Array.Empty<string>()
        };
    }

    private static OrthForm CreateSampleOrthForm(string id, string lexemeId)
    {
        return new OrthForm
        {
            Id = id,
            LexemeId = lexemeId,
            ScriptId = "latin",
            Surface = "linvaar",
            DerivationChain = Array.Empty<string>(),
            CreatedTick = CanonicalTick.FromLong(0),
            Ipa = "linva:r"
        };
    }

    private static Glyph CreateSampleGlyph(string id, string lexemeId)
    {
        return new Glyph
        {
            Id = id,
            LexemeId = lexemeId,
            ScriptId = "cjk_test",
            Radical = "WATER",
            PhoneticComponent = "LIN",
            Components = new[] { "comp1" },
            GlyphCode = "U+E001",
            StrokeCount = 8,
            Style = GlyphStyle.Regular,
            SimplifiedFrom = null,
            CreatedTick = CanonicalTick.FromLong(0),
            RadicalPosition = RadicalPosition.Left,
            Variants = new[]
            {
                new GlyphVariant
                {
                    GlyphCode = "U+E002",
                    VariantType = GlyphVariantType.Regional
                }
            }
        };
    }

    [CollectionProperty(CollectionName = "lexeme_derives_from")]
    private sealed class LexemeDerivesFromEdge
    {
        [DocumentProperty(Identifier = IdentifierType.Key)]
        public string Key { get; set; } = string.Empty;

        [DocumentProperty(Identifier = IdentifierType.EdgeFrom)]
        public string From { get; set; } = string.Empty;

        [DocumentProperty(Identifier = IdentifierType.EdgeTo)]
        public string To { get; set; } = string.Empty;
    }

    [CollectionProperty(CollectionName = "orthform_of")]
    private sealed class OrthFormOfEdge
    {
        [DocumentProperty(Identifier = IdentifierType.Key)]
        public string Key { get; set; } = string.Empty;

        [DocumentProperty(Identifier = IdentifierType.EdgeFrom)]
        public string From { get; set; } = string.Empty;

        [DocumentProperty(Identifier = IdentifierType.EdgeTo)]
        public string To { get; set; } = string.Empty;
    }

    [CollectionProperty(CollectionName = "glyph_evolves_from")]
    private sealed class GlyphEvolvesFromEdge
    {
        [DocumentProperty(Identifier = IdentifierType.Key)]
        public string Key { get; set; } = string.Empty;

        [DocumentProperty(Identifier = IdentifierType.EdgeFrom)]
        public string From { get; set; } = string.Empty;

        [DocumentProperty(Identifier = IdentifierType.EdgeTo)]
        public string To { get; set; } = string.Empty;
    }

    private static readonly LexemeDerivesFromEdge LexemeDerivesFromEdgeTypeAnchor = new();
    private static readonly OrthFormOfEdge OrthFormOfEdgeTypeAnchor = new();
    private static readonly GlyphEvolvesFromEdge GlyphEvolvesFromEdgeTypeAnchor = new();

    [Fact]
    public async Task LanguageRepository_Create_and_Get_round_trip_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        ILanguageModelMapper mapper = new LanguageModelMapper();
        var repo = new ArangoLanguageRepository(context, mapper);

        EnsureLanguageCollections(context);

        var id = $"lang_integration_{Guid.NewGuid():N}";
        var language = CreateSampleLanguage(id);

        await repo.CreateAsync(language);

        var loaded = await repo.GetAsync(id);

        Assert.NotNull(loaded);
        Assert.Equal(language.Id, loaded!.Id);
        Assert.Equal(language.Name, loaded.Name);
        Assert.Equal(language.Family, loaded.Family);
        Assert.Equal(language.Status, loaded.Status);
    }

    [Fact]
    public async Task LexemeRepository_Create_and_GetByLanguage_round_trip_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        ILanguageModelMapper mapper = new LanguageModelMapper();
        var langRepo = new ArangoLanguageRepository(context, mapper);
        var lexemeRepo = new ArangoLexemeRepository(context, mapper);

        EnsureLanguageCollections(context);

        var languageId = $"lang_lex_{Guid.NewGuid():N}";
        var language = CreateSampleLanguage(languageId);
        await langRepo.CreateAsync(language);

        var lexemeId = $"lex_{Guid.NewGuid():N}";
        var lexeme = CreateSampleLexeme(lexemeId, languageId);

        await lexemeRepo.CreateAsync(lexeme);

        var loaded = await lexemeRepo.GetAsync(lexemeId);
        Assert.NotNull(loaded);
        Assert.Equal(lexeme.Id, loaded!.Id);
        Assert.Equal(lexeme.LanguageId, loaded.LanguageId);

        var byLanguage = await lexemeRepo.GetByLanguageAsync(languageId);
        Assert.Contains(byLanguage, l => l.Id == lexemeId);
    }

    [Fact]
    public async Task LexemeRepository_Create_with_EtymologyId_creates_etymology_edge_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        ILanguageModelMapper mapper = new LanguageModelMapper();
        var langRepo = new ArangoLanguageRepository(context, mapper);
        var lexemeRepo = new ArangoLexemeRepository(context, mapper);

        EnsureLanguageCollections(context);

        var languageId = $"lang_lex_edge_{Guid.NewGuid():N}";
        var language = CreateSampleLanguage(languageId);
        await langRepo.CreateAsync(language);

        var rootId = $"lex_root_{Guid.NewGuid():N}";
        var root = CreateSampleLexeme(rootId, languageId);
        await lexemeRepo.CreateAsync(root);

        var derivedId = $"lex_derived_{Guid.NewGuid():N}";
        var derived = new Lexeme
        {
            Id = derivedId,
            LanguageId = languageId,
            Gloss = "child",
            SemanticField = SemanticField.Water,
            PartOfSpeech = PartOfSpeech.Noun,
            AbstractPhonology = "river",
            EtymologyId = rootId,
            CompoundComponents = null,
            CreatedTick = CanonicalTick.FromLong(0),
            DerivationHistory = Array.Empty<string>(),
            OrthFormIds = Array.Empty<string>(),
            GlyphIds = Array.Empty<string>()
        };

        await lexemeRepo.CreateAsync(derived);

        using var db = context.CreateDatabase();
        var fromId = $"lexemes/{derivedId}";
        var toId = $"lexemes/{rootId}";

        var edges = db.Query<LexemeDerivesFromEdge>()
            .Where(e => e.From == fromId && e.To == toId)
            .ToList();

        Assert.Single(edges);
    }

    [Fact]
    public async Task OrthFormRepository_Create_and_GetByLexeme_round_trip_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        ILanguageModelMapper mapper = new LanguageModelMapper();
        var langRepo = new ArangoLanguageRepository(context, mapper);
        var lexemeRepo = new ArangoLexemeRepository(context, mapper);
        var orthRepo = new ArangoOrthFormRepository(context, mapper);

        EnsureLanguageCollections(context);

        var languageId = $"lang_orth_{Guid.NewGuid():N}";
        var language = CreateSampleLanguage(languageId);
        await langRepo.CreateAsync(language);

        var lexemeId = $"lex_orth_{Guid.NewGuid():N}";
        var lexeme = CreateSampleLexeme(lexemeId, languageId);
        await lexemeRepo.CreateAsync(lexeme);

        var orthId = $"orth_{Guid.NewGuid():N}";
        var orth = CreateSampleOrthForm(orthId, lexemeId);

        await orthRepo.CreateAsync(orth);

        var loaded = await orthRepo.GetAsync(orthId);
        Assert.NotNull(loaded);
        Assert.Equal(orth.Id, loaded!.Id);
        Assert.Equal(orth.LexemeId, loaded.LexemeId);

        var byLexeme = await orthRepo.GetByLexemeAsync(lexemeId);
        Assert.Contains(byLexeme, o => o.Id == orthId);

        using var db = context.CreateDatabase();
        var fromId = $"orth_forms/{orthId}";
        var toId = $"lexemes/{lexemeId}";

        var edges = db.Query<OrthFormOfEdge>()
            .Where(e => e.From == fromId && e.To == toId)
            .ToList();

        Assert.Single(edges);
    }

    [Fact]
    public async Task GlyphRepository_Create_and_GetByScript_round_trip_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        ILanguageModelMapper mapper = new LanguageModelMapper();
        var langRepo = new ArangoLanguageRepository(context, mapper);
        var lexemeRepo = new ArangoLexemeRepository(context, mapper);
        var glyphRepo = new ArangoGlyphRepository(context, mapper);

        EnsureLanguageCollections(context);

        var languageId = $"lang_glyph_{Guid.NewGuid():N}";
        var language = CreateSampleLanguage(languageId);
        await langRepo.CreateAsync(language);

        var lexemeId = $"lex_glyph_{Guid.NewGuid():N}";
        var lexeme = CreateSampleLexeme(lexemeId, languageId);
        await lexemeRepo.CreateAsync(lexeme);

        var baseGlyphId = $"glyph_{Guid.NewGuid():N}";
        var baseGlyph = CreateSampleGlyph(baseGlyphId, lexemeId);

        await glyphRepo.CreateAsync(baseGlyph);

        var simplifiedGlyphId = $"glyph_simplified_{Guid.NewGuid():N}";
        var simplifiedGlyph = new Glyph
        {
            Id = simplifiedGlyphId,
            LexemeId = lexemeId,
            ScriptId = "cjk_test",
            Radical = "WATER",
            PhoneticComponent = "LIN",
            Components = new[] { "comp1" },
            GlyphCode = "U+E010",
            StrokeCount = 6,
            Style = GlyphStyle.Simplified,
            SimplifiedFrom = baseGlyphId,
            CreatedTick = CanonicalTick.FromLong(0),
            RadicalPosition = RadicalPosition.Left,
            Variants = null
        };

        await glyphRepo.CreateAsync(simplifiedGlyph);

        var loaded = await glyphRepo.GetAsync(baseGlyphId);
        Assert.NotNull(loaded);
        Assert.Equal(baseGlyph.Id, loaded!.Id);
        Assert.Equal(baseGlyph.LexemeId, loaded.LexemeId);

        var byScript = await glyphRepo.GetByScriptAsync("cjk_test");
        Assert.Contains(byScript, g => g.Id == baseGlyphId);
        Assert.Contains(byScript, g => g.Id == simplifiedGlyphId);

        using var db = context.CreateDatabase();
        var fromId = $"glyphs/{simplifiedGlyphId}";
        var toId = $"glyphs/{baseGlyphId}";

        var edges = db.Query<GlyphEvolvesFromEdge>()
            .Where(e => e.From == fromId && e.To == toId)
            .ToList();

        Assert.Single(edges);
    }
}
