using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;
using SimWorld.Core.Services;
using Plate.TimeDete.Time.Primitives;
using Xunit;
using LanguageModel = SimWorld.Language.Abstractions.Models.Language;

namespace SimWorld.Tests.Unit.Language;

public sealed class LanguageQueryServiceTests
{
    [Fact]
    public async Task GetEtymologyChainAsync_projects_lexemes_to_entries()
    {
        var lexemes = new List<Lexeme>
        {
            CreateLexeme("lex_leaf", "lang_modern", "leaf"),
            CreateLexeme("lex_parent", "lang_classical", "parent"),
        };

        var etymologyService = new StubEtymologyService(lexemes);
        var service = new LanguageQueryService(
            etymologyService,
            new StubLanguageRepository(Array.Empty<LanguageModel>()),
            new StubLexemeRepository(Array.Empty<Lexeme>()),
            new StubOrthFormRepository(Array.Empty<OrthForm>()),
            new StubGlyphRepository(Array.Empty<Glyph>()));

        var result = await service.GetEtymologyChainAsync("lex_leaf");

        Assert.Equal(2, result.Count);
        Assert.Equal("lex_leaf", result[0].LexemeId);
        Assert.Equal(0, result[0].Depth);
        Assert.Equal("lex_parent", result[1].LexemeId);
        Assert.Equal(1, result[1].Depth);
    }

    [Fact]
    public async Task FindCognatesAsync_projects_lexemes_to_cognate_entries()
    {
        var cognates = new List<Lexeme>
        {
            CreateLexeme("lex_a", "lang_a", "river"),
            CreateLexeme("lex_b", "lang_b", "river"),
        };

        var etymologyService = new StubEtymologyService(cognates);
        var service = new LanguageQueryService(
            etymologyService,
            new StubLanguageRepository(Array.Empty<LanguageModel>()),
            new StubLexemeRepository(Array.Empty<Lexeme>()),
            new StubOrthFormRepository(Array.Empty<OrthForm>()),
            new StubGlyphRepository(Array.Empty<Glyph>()));

        var result = await service.FindCognatesAsync("lex_proto");

        Assert.Equal(2, result.Count);
        Assert.Contains(result, c => c.LexemeId == "lex_a" && c.LanguageId == "lang_a");
        Assert.Contains(result, c => c.LexemeId == "lex_b" && c.LanguageId == "lang_b");
    }

    [Fact]
    public async Task GetMultiScriptFormsAsync_returns_all_orth_and_glyphs()
    {
        var lexeme = CreateLexeme("lex1", "lang1", "river");
        var orthForms = new[]
        {
            CreateOrthForm("orth1", "lex1", "latin1"),
            CreateOrthForm("orth2", "lex1", "latin2")
        };
        var glyphs = new[]
        {
            CreateGlyph("glyph1", "lex1", "cjk1")
        };

        var service = new LanguageQueryService(
            new StubEtymologyService(Array.Empty<Lexeme>()),
            new StubLanguageRepository(Array.Empty<LanguageModel>()),
            new StubLexemeRepository(new[] { lexeme }),
            new StubOrthFormRepository(orthForms),
            new StubGlyphRepository(glyphs));

        var result = await service.GetMultiScriptFormsAsync("lex1");

        Assert.Equal("lex1", result.Lexeme.Id);
        Assert.Equal(2, result.OrthForms.Count);
        Assert.Single(result.Glyphs);
    }

    [Fact]
    public async Task GetLanguageFamilyTreeAsync_builds_tree_from_parent_relationships()
    {
        var root = CreateLanguage("lang_root", null);
        var child1 = CreateLanguage("lang_child1", "lang_root");
        var child2 = CreateLanguage("lang_child2", "lang_root");
        var grandchild = CreateLanguage("lang_grandchild", "lang_child1");

        var repo = new StubLanguageRepository(new[] { root, child1, child2, grandchild });
        var service = new LanguageQueryService(
            new StubEtymologyService(Array.Empty<Lexeme>()),
            repo,
            new StubLexemeRepository(Array.Empty<Lexeme>()),
            new StubOrthFormRepository(Array.Empty<OrthForm>()),
            new StubGlyphRepository(Array.Empty<Glyph>()));

        var tree = await service.GetLanguageFamilyTreeAsync("lang_root");

        Assert.Equal("lang_root", tree.LanguageId);
        Assert.Equal(2, tree.Children.Count);
        var child1Node = Assert.Single(tree.Children, c => c.LanguageId == "lang_child1");
        Assert.Single(child1Node.Children);
        Assert.Equal("lang_grandchild", child1Node.Children[0].LanguageId);
    }

    private static Lexeme CreateLexeme(string id, string languageId, string gloss)
    {
        return new Lexeme
        {
            Id = id,
            LanguageId = languageId,
            Gloss = gloss,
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

    private static OrthForm CreateOrthForm(string id, string lexemeId, string surface)
    {
        return new OrthForm
        {
            Id = id,
            LexemeId = lexemeId,
            ScriptId = "latin",
            Surface = surface,
            DerivationChain = Array.Empty<string>(),
            CreatedTick = CanonicalTick.FromLong(0),
            Ipa = null
        };
    }

    private static Glyph CreateGlyph(string id, string lexemeId, string scriptId)
    {
        return new Glyph
        {
            Id = id,
            LexemeId = lexemeId,
            ScriptId = scriptId,
            Radical = "WATER",
            PhoneticComponent = "LIN",
            Components = new[] { "comp1" },
            GlyphCode = "U+E001",
            StrokeCount = 8,
            Style = GlyphStyle.Regular,
            SimplifiedFrom = null,
            CreatedTick = CanonicalTick.FromLong(0),
            RadicalPosition = RadicalPosition.Left,
            Variants = null
        };
    }

    private static LanguageModel CreateLanguage(string id, string? parentId)
    {
        return new LanguageModel
        {
            Id = id,
            Name = id,
            Family = "TestFamily",
            ParentLanguageId = parentId,
            BranchTick = CanonicalTick.FromLong(0),
            Phonemes = new PhonemeInventory
            {
                Consonants = Array.Empty<string>(),
                Vowels = Array.Empty<string>(),
                Diphthongs = Array.Empty<string>()
            },
            SyllableTemplates = Array.Empty<SyllableTemplate>(),
            LexemeIds = Array.Empty<string>(),
            ScriptIds = Array.Empty<string>(),
            CultureId = "culture",
            Status = LanguageStatus.Living
        };
    }

    private sealed class StubEtymologyService : IEtymologyService
    {
        private readonly IReadOnlyList<Lexeme> _lexemes;

        public StubEtymologyService(IReadOnlyList<Lexeme> lexemes)
        {
            _lexemes = lexemes ?? Array.Empty<Lexeme>();
        }

        public Task<IReadOnlyList<Lexeme>> GetEtymologyChainAsync(string lexemeId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_lexemes);
        }

        public Task<IReadOnlyList<Lexeme>> FindCognatesAsync(string protoLexemeId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_lexemes);
        }
    }

    private sealed class StubLanguageRepository : ILanguageRepository
    {
        private readonly IReadOnlyList<LanguageModel> _languages;

        public StubLanguageRepository(IReadOnlyList<LanguageModel> languages)
        {
            _languages = languages ?? Array.Empty<LanguageModel>();
        }

        public Task<LanguageModel?> GetAsync(string id, CancellationToken cancellationToken = default)
        {
            LanguageModel? lang = _languages.FirstOrDefault(l => l.Id == id);
            return Task.FromResult(lang);
        }

        public Task<IReadOnlyList<LanguageModel>> GetByFamilyAsync(string family, CancellationToken cancellationToken = default)
        {
            var items = _languages.Where(l => string.Equals(l.Family, family, StringComparison.Ordinal)).ToList();
            return Task.FromResult<IReadOnlyList<LanguageModel>>(items);
        }

        public Task<LanguageModel> CreateAsync(LanguageModel language, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task UpdateAsync(LanguageModel language, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }

    private sealed class StubLexemeRepository : ILexemeRepository
    {
        private readonly IReadOnlyList<Lexeme> _lexemes;

        public StubLexemeRepository(IReadOnlyList<Lexeme> lexemes)
        {
            _lexemes = lexemes ?? Array.Empty<Lexeme>();
        }

        public Task<Lexeme?> GetAsync(string id, CancellationToken cancellationToken = default)
        {
            Lexeme? lex = _lexemes.FirstOrDefault(l => l.Id == id);
            return Task.FromResult(lex);
        }

        public Task<IReadOnlyList<Lexeme>> GetByLanguageAsync(string languageId, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<Lexeme> CreateAsync(Lexeme lexeme, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task UpdateAsync(Lexeme lexeme, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task UpdateBatchAsync(IReadOnlyList<Lexeme> lexemes, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }

    private sealed class StubOrthFormRepository : IOrthFormRepository
    {
        private readonly IReadOnlyList<OrthForm> _orthForms;

        public StubOrthFormRepository(IReadOnlyList<OrthForm> orthForms)
        {
            _orthForms = orthForms ?? Array.Empty<OrthForm>();
        }

        public Task<OrthForm?> GetAsync(string id, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<IReadOnlyList<OrthForm>> GetByLexemeAsync(string lexemeId, CancellationToken cancellationToken = default)
        {
            var items = _orthForms.Where(o => o.LexemeId == lexemeId).ToList();
            return Task.FromResult<IReadOnlyList<OrthForm>>(items);
        }

        public Task<OrthForm> CreateAsync(OrthForm orthForm, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }

    private sealed class StubGlyphRepository : IGlyphRepository
    {
        private readonly IReadOnlyList<Glyph> _glyphs;

        public StubGlyphRepository(IReadOnlyList<Glyph> glyphs)
        {
            _glyphs = glyphs ?? Array.Empty<Glyph>();
        }

        public Task<Glyph?> GetAsync(string id, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<IReadOnlyList<Glyph>> GetByLexemeAsync(string lexemeId, CancellationToken cancellationToken = default)
        {
            var items = _glyphs.Where(g => g.LexemeId == lexemeId).ToList();
            return Task.FromResult<IReadOnlyList<Glyph>>(items);
        }

        public Task<IReadOnlyList<Glyph>> GetByScriptAsync(string scriptId, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<Glyph> CreateAsync(Glyph glyph, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }
}
