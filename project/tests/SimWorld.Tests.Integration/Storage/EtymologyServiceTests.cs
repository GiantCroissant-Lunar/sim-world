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

namespace SimWorld.Tests.Integration.Storage;

[Trait("Category", "Integration")]
public sealed class EtymologyServiceTests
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

    private static void EnsureLexemeCollection(ArangoDbContext context)
    {
        using var db = context.CreateDatabase();

        EnsureCollectionExists(db, "lexemes");
    }

    private static void EnsureCollectionExists(IArangoDatabase db, string name)
    {
        try
        {
            db.CreateCollection(name);
        }
        catch (ArangoServerException ex)
        {
            if (!ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase)
                && !ex.Message.Contains("duplicate name", StringComparison.OrdinalIgnoreCase))
            {
                throw;
            }
        }
    }

    private static Lexeme CreateLexeme(string id, string languageId, string? etymologyId = null)
    {
        return new Lexeme
        {
            Id = id,
            LanguageId = languageId,
            Gloss = "river",
            SemanticField = SemanticField.Water,
            PartOfSpeech = PartOfSpeech.Noun,
            AbstractPhonology = "river",
            EtymologyId = etymologyId,
            CompoundComponents = null,
            CreatedTick = CanonicalTick.FromLong(0),
            DerivationHistory = Array.Empty<string>(),
            OrthFormIds = Array.Empty<string>(),
            GlyphIds = Array.Empty<string>()
        };
    }

    [Fact]
    public async Task GetEtymologyChainAsync_returns_chain_from_lexeme_to_root_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        EnsureLexemeCollection(context);

        var mapper = new LanguageModelMapper();
        var lexemeRepository = new ArangoLexemeRepository(context, mapper);
        var service = new ArangoEtymologyService(context, mapper);

        var root = CreateLexeme($"lex_task23_root_{Guid.NewGuid():N}", "lang_proto");
        var middle = CreateLexeme($"lex_task23_mid_{Guid.NewGuid():N}", "lang_classical", root.Id);
        var leaf = CreateLexeme($"lex_task23_leaf_{Guid.NewGuid():N}", "lang_modern", middle.Id);

        await lexemeRepository.CreateAsync(root);
        await lexemeRepository.CreateAsync(middle);
        await lexemeRepository.CreateAsync(leaf);

        var chain = await service.GetEtymologyChainAsync(leaf.Id);

        Assert.Collection(
            chain,
            l => Assert.Equal(leaf.Id, l.Id),
            l => Assert.Equal(middle.Id, l.Id),
            l => Assert.Equal(root.Id, l.Id));
    }

    [Fact]
    public async Task FindCognatesAsync_returns_all_descendants_of_proto_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        EnsureLexemeCollection(context);

        var mapper = new LanguageModelMapper();
        var lexemeRepository = new ArangoLexemeRepository(context, mapper);
        var service = new ArangoEtymologyService(context, mapper);

        var proto = CreateLexeme($"lex_task23_proto_{Guid.NewGuid():N}", "lang_proto");
        var child1 = CreateLexeme($"lex_task23_child1_{Guid.NewGuid():N}", "lang_a", proto.Id);
        var child2 = CreateLexeme($"lex_task23_child2_{Guid.NewGuid():N}", "lang_b", proto.Id);
        var grandchild = CreateLexeme($"lex_task23_grandchild_{Guid.NewGuid():N}", "lang_c", child1.Id);

        await lexemeRepository.CreateAsync(proto);
        await lexemeRepository.CreateAsync(child1);
        await lexemeRepository.CreateAsync(child2);
        await lexemeRepository.CreateAsync(grandchild);

        var cognates = await service.FindCognatesAsync(proto.Id);

        Assert.Equal(3, cognates.Count);
        Assert.Contains(cognates, l => l.Id == child1.Id);
        Assert.Contains(cognates, l => l.Id == child2.Id);
        Assert.Contains(cognates, l => l.Id == grandchild.Id);
    }
}
