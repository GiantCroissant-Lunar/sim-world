using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Events;
using SimWorld.Language.Abstractions;
using SimWorld.Abstractions.Primordial;
using SimWorld.WorldCreation;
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

        // Mandatory semantic fields with minimum coverage (aligned with current SemanticField enum)
        var fieldCounts = new Dictionary<SemanticField, int>
        {
            [SemanticField.Water] = 20,
            [SemanticField.Earth] = 20,
            [SemanticField.Fire] = 15,
            [SemanticField.Air] = 15,
            [SemanticField.Life] = 20,
            [SemanticField.Plant] = 20,
            [SemanticField.Animal] = 25,
            [SemanticField.Time] = 15,
            [SemanticField.Space] = 15,
            [SemanticField.Quality] = 20,
            [SemanticField.Action] = 30,
            [SemanticField.Being] = 20,
            [SemanticField.Relation] = 15,
            [SemanticField.Place] = 15,
            [SemanticField.Tool] = 15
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
        await _lexemes.CreateManyAsync(lexemes).ConfigureAwait(false);

        // Emit vocabulary created event using current WorldEvent schema
        var payload = new
        {
            totalLexemes = lexemes.Count,
            semanticFieldCoverage = fieldCounts,
            sampleLexemes = lexemes
                .Take(10)
                .Select(l => new { l.Id, l.TrueForm, l.Meaning })
                .ToList()
        };

        using var payloadJson = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = worldId,
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = Rfc020EventTypes.LanguageEvents.PrimordialVocabularyCreated,
            DomainLayer = "Language",
            EntityType = "PrimordialLexeme",
            EntityId = $"primordial_{worldId}",
            Payload = payloadJson,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = "Primordial vocabulary created during world creation",
            SignificanceScore = 8
        };

        await _events.AppendEvent(worldEvent, ct).ConfigureAwait(false);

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
