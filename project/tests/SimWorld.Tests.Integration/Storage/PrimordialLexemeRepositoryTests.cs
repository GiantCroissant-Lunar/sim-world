using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Abstractions.Primordial;
using SimWorld.Storage.ArangoDB;
using SimWorld.Storage.ArangoDB.Repositories;
using Xunit;

namespace SimWorld.Tests.Integration.Storage;

[Trait("Category", "Integration")]
public sealed class PrimordialLexemeRepositoryTests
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

    private static void EnsurePrimordialLexemeCollection(ArangoDbContext context)
    {
        using var db = context.CreateDatabase();
        EnsureCollectionExists(db, "primordial_lexemes");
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

    private static PrimordialLexeme CreateRootLexeme(string id, SemanticField field, long createdTick = 0)
    {
        return new PrimordialLexeme
        {
            Id = id,
            TrueForm = "lin",
            Meaning = "test lexeme",
            Field = field,
            CreatedTick = createdTick,
            CompoundOf = null
        };
    }

    private static PrimordialLexeme CreateCompoundLexeme(string id, SemanticField field, IReadOnlyList<string> components, long createdTick = 0)
    {
        return new PrimordialLexeme
        {
            Id = id,
            TrueForm = "compound",
            Meaning = "compound lexeme",
            Field = field,
            CreatedTick = createdTick,
            CompoundOf = new List<string>(components)
        };
    }

    [Fact]
    public async Task Create_and_Get_round_trip_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions("simworld_primordial_lexemes_tests");
        using var context = new ArangoDbContext(options);
        context.EnsureDatabaseCreated();
        EnsurePrimordialLexemeCollection(context);

        var repository = new ArangoPrimordialLexemeRepository(context);

        var id = $"prim_lex_{Guid.NewGuid():N}";
        var lexeme = CreateRootLexeme(id, SemanticField.Water, createdTick: 0);

        await repository.CreateAsync(lexeme);

        var loaded = await repository.GetAsync(id);

        Assert.NotNull(loaded);
        Assert.Equal(lexeme.Id, loaded!.Id);
        Assert.Equal(lexeme.TrueForm, loaded.TrueForm);
        Assert.Equal(lexeme.Meaning, loaded.Meaning);
        Assert.Equal(lexeme.Field, loaded.Field);
        Assert.Equal(lexeme.CreatedTick, loaded.CreatedTick);
        Assert.Null(loaded.CompoundOf);
    }

    [Fact]
    public async Task GetBySemanticField_returns_lexemes_for_field_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions("simworld_primordial_lexemes_tests");
        using var context = new ArangoDbContext(options);
        context.EnsureDatabaseCreated();
        EnsurePrimordialLexemeCollection(context);

        var repository = new ArangoPrimordialLexemeRepository(context);

        var idWater = $"prim_lex_water_{Guid.NewGuid():N}";
        var idEarth = $"prim_lex_earth_{Guid.NewGuid():N}";

        var waterLexeme = CreateRootLexeme(idWater, SemanticField.Water, createdTick: 0);
        var earthLexeme = CreateRootLexeme(idEarth, SemanticField.Earth, createdTick: 0);

        await repository.CreateManyAsync(new[] { waterLexeme, earthLexeme });

        var waterLexemes = await repository.GetBySemanticFieldAsync(SemanticField.Water);

        Assert.Contains(waterLexemes, l => l.Id == idWater);
    }

    [Fact]
    public async Task Compounds_and_roots_round_trip_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions("simworld_primordial_lexemes_tests");
        using var context = new ArangoDbContext(options);
        context.EnsureDatabaseCreated();
        EnsurePrimordialLexemeCollection(context);

        var repository = new ArangoPrimordialLexemeRepository(context);

        var root1Id = $"prim_root_{Guid.NewGuid():N}";
        var root2Id = $"prim_root_{Guid.NewGuid():N}";
        var compoundId = $"prim_comp_{Guid.NewGuid():N}";

        var root1 = CreateRootLexeme(root1Id, SemanticField.Water, createdTick: 0);
        var root2 = CreateRootLexeme(root2Id, SemanticField.Earth, createdTick: 0);
        var compound = CreateCompoundLexeme(compoundId, SemanticField.Water, new[] { root1Id, root2Id }, createdTick: 0);

        await repository.CreateManyAsync(new[] { root1, root2, compound });

        var compounds = await repository.GetCompoundsAsync();
        var roots = await repository.GetRootsAsync();
        var byComponent = await repository.GetByCompoundComponentAsync(root1Id);

        Assert.Contains(compounds, l => l.Id == compoundId);
        Assert.Contains(roots, l => l.Id == root1Id);
        Assert.Contains(roots, l => l.Id == root2Id);
        Assert.Contains(byComponent, l => l.Id == compoundId);
    }
}
