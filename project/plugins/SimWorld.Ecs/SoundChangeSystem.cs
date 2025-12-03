using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Language;
using SimWorld.Abstractions.Language.Models;
using SimWorld.Time;

namespace SimWorld.Ecs;

/// <summary>
/// ECS system that applies sound change rules to all lexemes of a given language
/// using the configured <see cref="ISoundChangeEngine"/> and <see cref="ILexemeRepository"/>.
/// </summary>
public sealed class SoundChangeSystem : BaseSystem
{
    private readonly ILexemeRepository _lexemeRepository;
    private readonly ISoundChangeEngine _soundChangeEngine;
    private readonly string _worldId;
    private readonly string _languageId;
    private readonly Func<CancellationToken, Task<IReadOnlyList<SoundChangeRule>>> _rulesProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="SoundChangeSystem"/> class.
    /// </summary>
    /// <param name="world">Simulation world this system operates on.</param>
    /// <param name="eventStore">Event store for emitting language-related events (reserved for future use).</param>
    /// <param name="clock">Canonical clock used for simulation time.</param>
    /// <param name="lexemeRepository">Repository for lexemes.</param>
    /// <param name="soundChangeEngine">Engine used to apply sound change rules.</param>
    /// <param name="worldId">Identifier of the world whose language is being evolved.</param>
    /// <param name="languageId">Identifier of the language this system is responsible for.</param>
    /// <param name="rulesProvider">
    /// Delegate that supplies the current set of sound change rules for this language.
    /// This allows rules to be loaded from configuration, storage, or policies.
    /// </param>
    public SoundChangeSystem(
        SimulationWorld world,
        IEventStore eventStore,
        ICanonicalClock clock,
        ILexemeRepository lexemeRepository,
        ISoundChangeEngine soundChangeEngine,
        string worldId,
        string languageId,
        Func<CancellationToken, Task<IReadOnlyList<SoundChangeRule>>> rulesProvider)
        : base(world, eventStore, clock)
    {
        _lexemeRepository = lexemeRepository ?? throw new ArgumentNullException(nameof(lexemeRepository));
        _soundChangeEngine = soundChangeEngine ?? throw new ArgumentNullException(nameof(soundChangeEngine));
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
        _languageId = languageId ?? throw new ArgumentNullException(nameof(languageId));
        _rulesProvider = rulesProvider ?? throw new ArgumentNullException(nameof(rulesProvider));
    }

    /// <inheritdoc />
    public override async Task UpdateAsync(CancellationToken cancellationToken = default)
    {
        // Load the active rules for this language.
        var rules = await _rulesProvider(cancellationToken).ConfigureAwait(false);
        if (rules is null || rules.Count == 0)
        {
            return;
        }

        // Load all lexemes for the language. In future we can optimize by scoping
        // to lexemes marked as eligible for this evolution tick.
        var lexemes = await _lexemeRepository.GetByLanguageAsync(_languageId, cancellationToken)
            .ConfigureAwait(false);

        if (lexemes is null || lexemes.Count == 0)
        {
            return;
        }

        var updatedLexemes = new List<Lexeme>();
        var changes = new List<(Lexeme Original, Lexeme Updated, string Before, string After)>();

        foreach (var lexeme in lexemes)
        {
            var input = lexeme.AbstractPhonology ?? string.Empty;
            var transformed = _soundChangeEngine.ApplyRuleSet(input, rules);

            if (string.Equals(transformed, input, StringComparison.Ordinal))
            {
                continue; // No change for this lexeme.
            }

            // Append rule IDs to derivation history so we can trace which rules
            // contributed to the current form. Duplicates are allowed for now
            // (multiple passes over time).
            var history = new List<string>(lexeme.DerivationHistory ?? Array.Empty<string>());
            foreach (var rule in rules)
            {
                history.Add(rule.Id);
            }

            var updated = lexeme with
            {
                AbstractPhonology = transformed,
                DerivationHistory = history
            };

            updatedLexemes.Add(updated);
            changes.Add((lexeme, updated, input, transformed));
        }

        if (updatedLexemes.Count == 0)
        {
            return;
        }

        await _lexemeRepository.UpdateBatchAsync(updatedLexemes, cancellationToken)
            .ConfigureAwait(false);

        // Emit a single SoundShift world event summarising the change.
        var now = DateTimeOffset.UtcNow;
        var ruleIds = rules.Select(r => r.Id).Distinct().ToArray();
        var affectedLexemeIds = updatedLexemes.Select(l => l.Id).ToArray();

        var examples = changes
            .Take(10)
            .Select(c => new
            {
                lexemeId = c.Updated.Id,
                before = c.Before,
                after = c.After
            })
            .ToArray();

        var payload = new
        {
            languageId = _languageId,
            ruleIds,
            affectedLexemeIds,
            exampleCount = examples.Length,
            examples
        };

        var payloadDoc = JsonSerializer.SerializeToDocument(payload);

        var worldEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = Clock.CurrentTick.Value,
            RecordedAt = now,
            EventType = "SoundShift",
            DomainLayer = "Language",
            EntityType = "Language",
            EntityId = _languageId,
            Payload = payloadDoc,
            PreviousHash = null,
            Hash = string.Empty,
            CausalEventId = null,
            CausalChainId = null,
            Description = $"Applied {rules.Count} sound change rule(s) to language '{_languageId}'.",
            SignificanceScore = null
        };

        await EventStore.AppendEvent(worldEvent, cancellationToken).ConfigureAwait(false);
    }
}
