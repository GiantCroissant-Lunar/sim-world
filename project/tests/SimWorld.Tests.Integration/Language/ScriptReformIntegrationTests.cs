using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Abstractions;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;
using SimWorld.Language.Abstractions.Mapping;
using SimWorld.EventSourcing;
using SimWorld.Ecs;
using SimWorld.Storage.ArangoDB;
using SimWorld.Storage.ArangoDB.Repositories;
using SimWorld.Time.Runtime;
using Xunit;

namespace SimWorld.Tests.Integration.Language;

[Trait("Category", "Integration")]
public sealed class ScriptReformIntegrationTests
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

    private static void EnsureGlyphCollections(ArangoDbContext context)
    {
        _ = GlyphEvolvesFromEdgeTypeAnchor;

        using var db = context.CreateDatabase();

        EnsureCollectionExists(db, "glyphs");
        EnsureCollectionExists(db, "glyph_evolves_from");
        EnsureCollectionExists(db, "events");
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

    private sealed class FakeScriptReformEngine : IScriptReformEngine
    {
        private readonly IReadOnlyList<Glyph> _result;

        public FakeScriptReformEngine(IReadOnlyList<Glyph> result)
        {
            _result = result;
        }

        public IReadOnlyList<Glyph> GenerateSimplificationReform(string scriptId, IReadOnlyList<Glyph> existingGlyphs, int targetMaxStrokeCount)
        {
            return _result;
        }

        public Task<IReadOnlyList<Glyph>> ApplyReformAsync(string scriptId, IReadOnlyList<Glyph> existingGlyphs, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_result);
        }
    }

    private static Glyph CreateGlyph(string id, string lexemeId, string scriptId, int strokes)
    {
        return new Glyph
        {
            Id = id,
            LexemeId = lexemeId,
            ScriptId = scriptId,
            Radical = "WATER",
            PhoneticComponent = "LIN",
            Components = Array.Empty<string>(),
            GlyphCode = "U+E001",
            StrokeCount = strokes,
            Style = GlyphStyle.Regular,
            SimplifiedFrom = null,
            CreatedTick = Plate.TimeDete.Time.Primitives.CanonicalTick.FromLong(0),
            RadicalPosition = RadicalPosition.Left,
            Variants = null
        };
    }

    private static ArangoGlyphRepository CreateGlyphRepository(ArangoDbContext context)
    {
        ILanguageModelMapper mapper = new LanguageModelMapper();
        return new ArangoGlyphRepository(context, mapper);
    }

    private static (Glyph Original1, Glyph Original2, Glyph Simplified1, Glyph Simplified2) CreateScenarioGlyphs(
        string scriptId,
        string lexemeId1,
        string lexemeId2)
    {
        var original1 = CreateGlyph($"glyph_{Guid.NewGuid():N}", lexemeId1, scriptId, 20);
        var original2 = CreateGlyph($"glyph_{Guid.NewGuid():N}", lexemeId2, scriptId, 18);

        var simplified1 = original1 with
        {
            Id = $"glyph_simpl_{Guid.NewGuid():N}",
            StrokeCount = 10,
            Style = GlyphStyle.Simplified,
            SimplifiedFrom = original1.Id
        };

        var simplified2 = original2 with
        {
            Id = $"glyph_simpl_{Guid.NewGuid():N}",
            StrokeCount = 9,
            Style = GlyphStyle.Simplified,
            SimplifiedFrom = original2.Id
        };

        return (original1, original2, simplified1, simplified2);
    }

    private static async Task PersistGlyphsAsync(
        ArangoGlyphRepository glyphRepo,
        Glyph original1,
        Glyph original2)
    {
        await glyphRepo.CreateAsync(original1);
        await glyphRepo.CreateAsync(original2);
    }

    private static FakeScriptReformEngine CreateEngine(Glyph simplified1, Glyph simplified2)
    {
        return new FakeScriptReformEngine(new[] { simplified1, simplified2 });
    }

    private static EventStore CreateEventStore(ArangoDbContext context)
    {
        var eventRepository = new EventRepository(context);
        return new EventStore(eventRepository);
    }

    private static ScriptReformSystem CreateSystem(
        SimulationWorld world,
        IEventStore eventStore,
        CanonicalClock clock,
        ArangoGlyphRepository glyphRepo,
        IScriptReformEngine engine,
        string worldId,
        string languageId,
        string scriptId)
    {
        return new ScriptReformSystem(
            world,
            eventStore,
            clock,
            glyphRepo,
            engine,
            worldId,
            languageId,
            scriptId);
    }

    private static async Task AssertGlyphsAsync(
        ArangoGlyphRepository glyphRepo,
        string scriptId,
        IReadOnlyList<string> expectedIds,
        CancellationToken cancellationToken)
    {
        var glyphs = await glyphRepo.GetByScriptAsync(scriptId, cancellationToken);
        Assert.Equal(expectedIds.Count, glyphs.Count);

        foreach (var id in expectedIds)
        {
            Assert.Contains(glyphs, g => g.Id == id);
        }
    }

    private static void AssertEdges(ArangoDbContext context, (string FromId, string ToId) edge1, (string FromId, string ToId) edge2)
    {
        using var db = context.CreateDatabase();

        var edges = db.Query<GlyphEvolvesFromEdge>().ToList();

        Assert.Contains(edges, e => e.From == $"glyphs/{edge1.FromId}" && e.To == $"glyphs/{edge1.ToId}");
        Assert.Contains(edges, e => e.From == $"glyphs/{edge2.FromId}" && e.To == $"glyphs/{edge2.ToId}");
    }

    private static async Task AssertScriptReformEventAsync(
        IEventStore eventStore,
        string worldId,
        string languageId,
        string scriptId,
        string simplifiedId1,
        string simplifiedId2,
        string ancestorId1,
        string ancestorId2)
    {
        var query = new EventQuery
        {
            WorldId = worldId,
            FromTick = null,
            ToTick = null,
            DomainLayer = "Language",
            EntityType = "Script",
            EntityId = scriptId,
            EventTypes = new[] { "ScriptReform" }
        };

        var events = await eventStore.QueryEvents(query, CancellationToken.None);
        var evt = Assert.Single(events);
        Assert.Equal("ScriptReform", evt.EventType);
        Assert.Equal(worldId, evt.WorldId);
        Assert.Equal("Language", evt.DomainLayer);
        Assert.Equal("Script", evt.EntityType);
        Assert.Equal(scriptId, evt.EntityId);

        var root = evt.Payload.RootElement;
        Assert.Equal(languageId, root.GetProperty("languageId").GetString());
        Assert.Equal(scriptId, root.GetProperty("scriptId").GetString());

        var payloadSimplifiedIds = root.GetProperty("simplifiedGlyphIds").EnumerateArray().Select(e => e.GetString()).ToArray();
        Assert.Contains(simplifiedId1, payloadSimplifiedIds);
        Assert.Contains(simplifiedId2, payloadSimplifiedIds);

        var ancestorIds = root.GetProperty("ancestorGlyphIds").EnumerateArray().Select(e => e.GetString()).ToArray();
        Assert.Contains(ancestorId1, ancestorIds);
        Assert.Contains(ancestorId2, ancestorIds);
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

    private static readonly GlyphEvolvesFromEdge GlyphEvolvesFromEdgeTypeAnchor = new();

    [Fact]
    public async Task ScriptReformSystem_persists_simplified_glyphs_edges_and_event_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        var glyphRepo = CreateGlyphRepository(context);
        EnsureGlyphCollections(context);

        var scriptId = $"cjk_reform_{Guid.NewGuid():N}";
        var lexemeId1 = $"lex_{Guid.NewGuid():N}";
        var lexemeId2 = $"lex_{Guid.NewGuid():N}";

        var (original1, original2, simplified1, simplified2) = CreateScenarioGlyphs(scriptId, lexemeId1, lexemeId2);

        await PersistGlyphsAsync(glyphRepo, original1, original2);

        var engine = CreateEngine(simplified1, simplified2);

        var eventStore = CreateEventStore(context);
        using var world = SimulationWorld.Create();
        var clock = new CanonicalClock();

        var worldId = $"world_reform_{Guid.NewGuid():N}";
        var languageId = $"lang_cjk_{Guid.NewGuid():N}";

        var system = CreateSystem(world, eventStore, clock, glyphRepo, engine, worldId, languageId, scriptId);

        await system.UpdateAsync(CancellationToken.None);

        await AssertGlyphsAsync(
            glyphRepo,
            scriptId,
            expectedIds: new[] { original1.Id, original2.Id, simplified1.Id, simplified2.Id },
            cancellationToken: CancellationToken.None);

        AssertEdges(context, edge1: (simplified1.Id, original1.Id), edge2: (simplified2.Id, original2.Id));

        await AssertScriptReformEventAsync(
            eventStore,
            worldId,
            languageId,
            scriptId,
            simplifiedId1: simplified1.Id,
            simplifiedId2: simplified2.Id,
            ancestorId1: original1.Id,
            ancestorId2: original2.Id);
    }
}
