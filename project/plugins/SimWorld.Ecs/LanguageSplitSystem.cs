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
using LanguageModel = SimWorld.Language.Abstractions.Models.Language;
using SimWorld.Time;
using AbstractionsCanonicalTick = Plate.TimeDete.Time.Primitives.CanonicalTick;

namespace SimWorld.Ecs;

public sealed class LanguageSplitSystem : BaseSystem
{
    private readonly ILanguageRepository _languageRepository;
    private readonly ILexemeRepository _lexemeRepository;
    private readonly string _worldId;

    public LanguageSplitSystem(
        SimulationWorld world,
        IEventStore eventStore,
        ICanonicalClock clock,
        ILanguageRepository languageRepository,
        ILexemeRepository lexemeRepository,
        string worldId)
        : base(world, eventStore, clock)
    {
        _languageRepository = languageRepository ?? throw new ArgumentNullException(nameof(languageRepository));
        _lexemeRepository = lexemeRepository ?? throw new ArgumentNullException(nameof(lexemeRepository));
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
    }

    public override Task UpdateAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public async Task<LanguageModel> SplitLanguageAsync(
        LanguageModel parent,
        long tick,
        string reason,
        CancellationToken cancellationToken = default)
    {
        if (parent is null) throw new ArgumentNullException(nameof(parent));
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Reason cannot be null or whitespace.", nameof(reason));
        if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));

        var branchTick = AbstractionsCanonicalTick.FromLong(tick);

        var parentLexemes = await _lexemeRepository
            .GetByLanguageAsync(parent.Id, cancellationToken)
            .ConfigureAwait(false);

        var daughterId = $"lang_{Guid.NewGuid():N}";
        var daughterLexemeIds = new List<string>();
        var newLexemes = new List<Lexeme>();

        foreach (var lexeme in parentLexemes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var newLexemeId = $"lex_{Guid.NewGuid():N}";

            var newLexeme = new Lexeme
            {
                Id = newLexemeId,
                LanguageId = daughterId,
                Gloss = lexeme.Gloss,
                SemanticField = lexeme.SemanticField,
                PartOfSpeech = lexeme.PartOfSpeech,
                AbstractPhonology = lexeme.AbstractPhonology,
                EtymologyId = lexeme.Id,
                CompoundComponents = lexeme.CompoundComponents,
                CreatedTick = branchTick,
                DerivationHistory = lexeme.DerivationHistory ?? Array.Empty<string>(),
                OrthFormIds = Array.Empty<string>(),
                GlyphIds = Array.Empty<string>()
            };

            var saved = await _lexemeRepository
                .CreateAsync(newLexeme, cancellationToken)
                .ConfigureAwait(false);

            daughterLexemeIds.Add(saved.Id);
            newLexemes.Add(saved);
        }

        var daughter = new LanguageModel
        {
            Id = daughterId,
            Name = parent.Name,
            Family = parent.Family,
            ParentLanguageId = parent.Id,
            BranchTick = branchTick,
            Phonemes = parent.Phonemes,
            SyllableTemplates = parent.SyllableTemplates,
            LexemeIds = daughterLexemeIds.ToArray(),
            ScriptIds = parent.ScriptIds,
            CultureId = parent.CultureId,
            Status = parent.Status
        };

        var createdDaughter = await _languageRepository
            .CreateAsync(daughter, cancellationToken)
            .ConfigureAwait(false);

        await EmitLanguageSplitEventAsync(parent, createdDaughter, newLexemes, tick, reason, cancellationToken)
            .ConfigureAwait(false);

        return createdDaughter;
    }

    private async Task EmitLanguageSplitEventAsync(
        LanguageModel parent,
        LanguageModel daughter,
        IReadOnlyList<Lexeme> newLexemes,
        long tick,
        string reason,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var lexemeIds = newLexemes.Select(l => l.Id).ToArray();
        var phonemes = parent.Phonemes;

        var payload = new
        {
            parentLanguageId = parent.Id,
            daughterLanguageId = daughter.Id,
            family = parent.Family,
            splitReason = reason,
            branchTick = tick,
            inheritedLexemeCount = lexemeIds.Length,
            inheritedLexemeIds = lexemeIds,
            phonemeInventory = new
            {
                consonantCount = phonemes.Consonants.Count,
                vowelCount = phonemes.Vowels.Count,
                diphthongCount = phonemes.Diphthongs.Count
            }
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = tick,
            RecordedAt = now,
            EventType = "LanguageSplit",
            DomainLayer = "Language",
            EntityType = "Language",
            EntityId = daughter.Id,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"Split language '{parent.Id}' into '{daughter.Id}' ({reason}).",
            SignificanceScore = null
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }
}
