using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Events;
using SimWorld.Abstractions.Language;
using SimWorld.Abstractions.Primordial;
using SimWorld.Abstractions.WorldCreation;
using System.Text.Json;

namespace SimWorld.Core.Services.WorldCreation;

/// <summary>
/// Generates the primordial vocabulary (true names).
/// </summary>
public class PrimordialBootstrapper
{
    private readonly IPrimordialNameGenerator _generator;
    private readonly IPrimordialLexemeRepository _lexemes;
    private readonly IEventStore _events;

    public PrimordialBootstrapper(
        IPrimordialNameGenerator generator,
        IPrimordialLexemeRepository lexemes,
        IEventStore events)
    {
        _generator = generator;
        _lexemes = lexemes;
        _events = events;
    }

    public async Task<PrimordialBootstrapResult> BootstrapAsync(
        string worldId,
        WorldCreationConfig config,
        CancellationToken ct)
    {
        var tick = 0; // Primordial exists at genesis
        var rng = new Random((int)config.Seed + 2000);

        // Generate core semantic vocabulary
        var lexemes = new List<PrimordialLexeme>();

        // Mandatory semantic fields with minimum coverage
        var fieldCounts = new Dictionary<SemanticField, int>
        {
            [SemanticField.WATER] = 20,
            [SemanticField.EARTH] = 20,
            [SemanticField.FIRE] = 15,
            [SemanticField.AIR] = 15,
            [SemanticField.LIFE] = 20,
            [SemanticField.DEATH] = 10,
            [SemanticField.PERSON] = 25,
            [SemanticField.ANIMAL] = 30,
            [SemanticField.PLANT] = 25,
            [SemanticField.BODY] = 20,
            [SemanticField.FOOD] = 20,
            [SemanticField.TOOL] = 20,
            [SemanticField.BUILDING] = 15,
            [SemanticField.ABSTRACT] = 30,
            [SemanticField.EMOTION] = 25,
            [SemanticField.ACTION] = 40,
            [SemanticField.QUANTITY] = 20,
            [SemanticField.QUALITY] = 30,
            [SemanticField.TIME] = 20,
            [SemanticField.SPACE] = 25,
            [SemanticField.SOCIETY] = 20,
            [SemanticField.RELIGION] = 15,
            [SemanticField.MAGIC] = 20
        };

        foreach (var (field, count) in fieldCounts)
        {
            for (int i = 0; i < Math.Min(count, config.PrimordialLexemeCount / fieldCounts.Count); i++)
            {
                var lexeme = _generator.GenerateLexeme(field, rng);
                lexemes.Add(lexeme);
            }
        }

        // Fill remaining with random fields
        while (lexemes.Count < config.PrimordialLexemeCount)
        {
            var field = (SemanticField)rng.Next(Enum.GetValues<SemanticField>().Length);
            var lexeme = _generator.GenerateLexeme(field, rng);
            lexemes.Add(lexeme);
        }

        // Persist lexemes
        await _lexemes.BulkInsertAsync(worldId, lexemes, ct);

        // Emit vocabulary created event
        await _events.AppendEvent(new WorldEvent
        {
            WorldId = worldId,
            Tick = tick,
            EventType = Rfc020EventTypes.Language.PrimordialVocabularyCreated,
            DomainLayer = "Language",
            EntityType = "PrimordialLexeme",
            EntityId = $"primordial_{worldId}",
            Payload = JsonSerializer.Serialize(new
            {
                TotalLexemes = lexemes.Count,
                SemanticFieldCoverage = fieldCounts,
                SampleLexemes = lexemes.Take(10).Select(l => new { l.Id, l.TrueForm, l.Meaning })
            }),
            PreviousHash = null, // Will be set by event store
            Timestamp = DateTimeOffset.UtcNow
        }, ct);

        return new PrimordialBootstrapResult
        {
            LexemeCount = lexemes.Count,
            SemanticFieldCoverage = fieldCounts
        };
    }
}

/// <summary>
/// Result of primordial bootstrap stage.
/// </summary>
public record PrimordialBootstrapResult
{
    public required int LexemeCount { get; init; }
    public required Dictionary<SemanticField, int> SemanticFieldCoverage { get; init; }
}
