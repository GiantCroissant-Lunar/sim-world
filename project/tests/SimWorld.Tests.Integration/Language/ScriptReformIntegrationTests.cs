using System;
using SimWorld.Time.Primitives;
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
            CreatedTick = SimWorld.Time.Primitives.CanonicalTick.FromLong(0),
            RadicalPosition = RadicalPosition.Left,
            Variants = null
        };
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

    [Fact]
    public async Task ScriptReformSystem_persists_simplified_glyphs_edges_and_event_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        ILanguageModelMapper mapper = new LanguageModelMapper();
        var glyphRepo = new ArangoGlyphRepository(context, mapper);

        EnsureGlyphCollections(context);

        var scriptId = $"cjk_reform_{Guid.NewGuid():N}";
        var lexemeId1 = $"lex_{Guid.NewGuid():N}";
        var lexemeId2 = $"lex_{Guid.NewGuid():N}";

        var original1 = CreateGlyph($"glyph_{Guid.NewGuid():N}", lexemeId1, scriptId, 20);
        var original2 = CreateGlyph($"glyph_{Guid.NewGuid():N}", lexemeId2, scriptId, 18);

        await glyphRepo.CreateAsync(original1);
        await glyphRepo.CreateAsync(original2);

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

        var engine = new FakeScriptReformEngine(new[] { simplified1, simplified2 });

        var eventRepository = new EventRepository(context);
        var eventStore = new EventStore(eventRepository);
        using var world = SimulationWorld.Create();
        var clock = new CanonicalClock();

        var worldId = $"world_reform_{Guid.NewGuid():N}";
        var languageId = $"lang_cjk_{Guid.NewGuid():N}";

        var system = new ScriptReformSystem(
            world,
            eventStore,
            clock,
            glyphRepo,
            engine,
            worldId,
            languageId,
            scriptId);

        await system.UpdateAsync(CancellationToken.None);

        var glyphs = await glyphRepo.GetByScriptAsync(scriptId, CancellationToken.None);
        Assert.Equal(4, glyphs.Count);

        var simplifiedIds = new[] { simplified1.Id, simplified2.Id };
        var baseIds = new[] { original1.Id, original2.Id };

        foreach (var id in simplifiedIds)
        {
            Assert.Contains(glyphs, g => g.Id == id);
        }

        foreach (var id in baseIds)
        {
            Assert.Contains(glyphs, g => g.Id == id);
        }

        using (var db = context.CreateDatabase())
        {
            var from1 = $"glyphs/{simplified1.Id}";
            var to1 = $"glyphs/{original1.Id}";
            var from2 = $"glyphs/{simplified2.Id}";
            var to2 = $"glyphs/{original2.Id}";

            var edges = db.Query<GlyphEvolvesFromEdge>().ToList();

            Assert.Contains(edges, e => e.From == from1 && e.To == to1);
            Assert.Contains(edges, e => e.From == from2 && e.To == to2);
        }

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
        Assert.Contains(simplified1.Id, payloadSimplifiedIds);
        Assert.Contains(simplified2.Id, payloadSimplifiedIds);

        var ancestorIds = root.GetProperty("ancestorGlyphIds").EnumerateArray().Select(e => e.GetString()).ToArray();
        Assert.Contains(original1.Id, ancestorIds);
        Assert.Contains(original2.Id, ancestorIds);
    }
}
