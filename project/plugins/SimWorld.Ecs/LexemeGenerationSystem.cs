using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;
using SimWorld.Time;
using AbstractionsCanonicalTick = Plate.TimeDete.Time.Primitives.CanonicalTick;

namespace SimWorld.Ecs;

/// <summary>
/// ECS system responsible for creating new lexemes via derivation or compounding
/// and emitting corresponding <c>LexemeCreated</c> events.
/// </summary>
public sealed class LexemeGenerationSystem : BaseSystem
{
    private readonly ILexemeRepository _lexemeRepository;
    private readonly string _worldId;
    private readonly string _languageId;

    public LexemeGenerationSystem(
        SimulationWorld world,
        IEventStore eventStore,
        ICanonicalClock clock,
        ILexemeRepository lexemeRepository,
        string worldId,
        string languageId)
        : base(world, eventStore, clock)
    {
        _lexemeRepository = lexemeRepository ?? throw new ArgumentNullException(nameof(lexemeRepository));
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
        _languageId = languageId ?? throw new ArgumentNullException(nameof(languageId));
    }

    /// <inheritdoc />
    public override Task UpdateAsync(CancellationToken cancellationToken = default)
    {
        // LexemeGenerationSystem is driven via its explicit creation methods rather
        // than the scheduled Update loop for now.
        return Task.CompletedTask;
    }

    /// <summary>
    /// Creates a new lexeme derived from a parent lexeme (e.g., via sound change),
    /// setting the appropriate etymology link and emitting a <c>LexemeCreated</c> event.
    /// </summary>
    public async Task<Lexeme> CreateDerivedLexemeAsync(
        Lexeme parent,
        string newForm,
        long tick,
        CancellationToken cancellationToken = default)
    {
        if (parent is null) throw new ArgumentNullException(nameof(parent));
        if (string.IsNullOrWhiteSpace(newForm)) throw new ArgumentException("New form cannot be null or whitespace.", nameof(newForm));
        if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));

        if (!string.Equals(parent.LanguageId, _languageId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Parent lexeme language '{parent.LanguageId}' does not match system language '{_languageId}'.");
        }

        var createdTick = AbstractionsCanonicalTick.FromLong(tick);
        var id = $"lex_{Guid.NewGuid():N}";

        var derived = new Lexeme
        {
            Id = id,
            LanguageId = _languageId,
            Gloss = parent.Gloss,
            SemanticField = parent.SemanticField,
            PartOfSpeech = parent.PartOfSpeech,
            AbstractPhonology = newForm,
            EtymologyId = parent.Id,
            CompoundComponents = null,
            CreatedTick = createdTick,
            DerivationHistory = parent.DerivationHistory ?? Array.Empty<string>(),
            OrthFormIds = Array.Empty<string>(),
            GlyphIds = Array.Empty<string>()
        };

        var saved = await _lexemeRepository.CreateAsync(derived, cancellationToken).ConfigureAwait(false);

        await EmitLexemeCreatedEventAsync(
            saved,
            creationType: "Derived",
            componentIds: null,
            tick: tick,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return saved;
    }

    /// <summary>
    /// Creates a new compound lexeme from two or more component lexemes, wiring up
    /// compound component IDs and emitting a <c>LexemeCreated</c> event.
    /// </summary>
    public async Task<Lexeme> CreateCompoundLexemeAsync(
        IReadOnlyList<Lexeme> components,
        long tick,
        CancellationToken cancellationToken = default)
    {
        if (components is null) throw new ArgumentNullException(nameof(components));
        if (components.Count < 2) throw new ArgumentException("At least two components are required for a compound lexeme.", nameof(components));
        if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));

        var first = components[0];
        if (components.Any(c => !string.Equals(c.LanguageId, first.LanguageId, StringComparison.Ordinal)))
        {
            throw new InvalidOperationException("All components of a compound lexeme must belong to the same language.");
        }

        if (!string.Equals(first.LanguageId, _languageId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Compound components language '{first.LanguageId}' does not match system language '{_languageId}'.");
        }

        var createdTick = AbstractionsCanonicalTick.FromLong(tick);
        var id = $"lex_{Guid.NewGuid():N}";

        var gloss = string.Join("-", components.Select(c => c.Gloss));
        var componentIds = components.Select(c => c.Id).ToList();

        // Use the semantic field and part of speech of the final component as head.
        var head = components[components.Count - 1];

        var compound = new Lexeme
        {
            Id = id,
            LanguageId = first.LanguageId,
            Gloss = gloss,
            SemanticField = head.SemanticField,
            PartOfSpeech = head.PartOfSpeech,
            AbstractPhonology = head.AbstractPhonology,
            EtymologyId = null,
            CompoundComponents = componentIds,
            CreatedTick = createdTick,
            DerivationHistory = Array.Empty<string>(),
            OrthFormIds = Array.Empty<string>(),
            GlyphIds = Array.Empty<string>()
        };

        var saved = await _lexemeRepository.CreateAsync(compound, cancellationToken).ConfigureAwait(false);

        await EmitLexemeCreatedEventAsync(
            saved,
            creationType: "Compound",
            componentIds: componentIds,
            tick: tick,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return saved;
    }

    private async Task EmitLexemeCreatedEventAsync(
        Lexeme lexeme,
        string creationType,
        IReadOnlyList<string>? componentIds,
        long tick,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var payload = new
        {
            languageId = lexeme.LanguageId,
            gloss = lexeme.Gloss,
            abstractPhonology = lexeme.AbstractPhonology,
            semanticField = lexeme.SemanticField.ToString(),
            creationType,
            compoundComponents = componentIds?.ToArray() ?? Array.Empty<string>()
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = now,
            EventType = "LexemeCreated",
            DomainLayer = "Language",
            EntityType = "Lexeme",
            EntityId = lexeme.Id,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"Created {creationType} lexeme '{lexeme.Id}' for language '{lexeme.LanguageId}'.",
            SignificanceScore = null
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }
}
