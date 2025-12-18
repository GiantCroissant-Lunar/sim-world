using System;
using System.Text.Json;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Language.Abstractions;
using LanguageModel = SimWorld.Language.Abstractions.Models.Language;
using World = SimWorld.Abstractions.World;

namespace SimWorld.Language.Ecs.Systems;

/// <summary>
/// ECS system responsible for language simulation including sound changes,
/// lexical evolution, and language split events.
/// </summary>
public class LanguageSystem : ILanguageSystem
{
    private readonly ILanguageRepository _languageRepository;
    private readonly IEventStore _eventStore;

    private long _lastLanguageUpdateTick;
    private const long LanguageUpdateInterval = 5000; // Update every 5000 ticks (cultural timescale)

    public LanguageSystem(
        ILanguageRepository languageRepository,
        IEventStore eventStore)
    {
        _languageRepository = languageRepository ?? throw new ArgumentNullException(nameof(languageRepository));
        _eventStore = eventStore ?? throw new ArgumentNullException(nameof(eventStore));
    }

    public async Task UpdateAsync(World world, float deltaTime)
    {
        if (world is null) throw new ArgumentNullException(nameof(world));

        // Only update languages at configured intervals (cultural timescale)
        if (world.CurrentTick - _lastLanguageUpdateTick < LanguageUpdateInterval)
        {
            return;
        }

        // 1. Apply sound changes
        await ApplySoundChanges(world);

        // 2. Detect language splits
        await DetectLanguageSplits(world);

        // 3. Process lexical borrowing
        await ProcessLexicalBorrowing(world);

        _lastLanguageUpdateTick = world.CurrentTick;
    }

    private async Task ApplySoundChanges(World world)
    {
        // In a full implementation:
        // 1. Query active sound change rules
        // 2. Apply phonological changes to lexemes
        // 3. Track cumulative changes for divergence detection

        // Placeholder - sound change logic
        await Task.CompletedTask;
    }

    private async Task DetectLanguageSplits(World world)
    {
        // In a full implementation:
        // 1. Track mutual intelligibility between dialect groups
        // 2. When divergence exceeds threshold, emit LanguageSplit event
        // 3. Create new language record

        // Placeholder - language split detection
        await Task.CompletedTask;
    }

    private async Task ProcessLexicalBorrowing(World world)
    {
        // In a full implementation:
        // 1. Query culture contact events
        // 2. Determine borrowing probability based on prestige, trade
        // 3. Add borrowed lexemes to receiving language
        // 4. Emit Borrowing event for significant borrowings

        // Placeholder - lexical borrowing
        await Task.CompletedTask;
    }

    private async Task EmitLanguageSplitEvent(
        World world,
        LanguageModel parentLanguage,
        string newLanguageId,
        string divergenceRegionId)
    {
        var payload = JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            parentLanguageId = parentLanguage.Id,
            newLanguageId,
            divergenceRegion = divergenceRegionId,
            splitType = "Dialect",
            divergenceTime = world.CurrentTick
        }));

        var splitEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = world.Id,
            SchemaVersion = 1,
            Tick = world.CurrentTick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "LanguageSplit",
            DomainLayer = "Language",
            EntityType = "Language",
            EntityId = newLanguageId,
            Payload = payload,
            PreviousHash = null,
            Hash = string.Empty,
            Description = $"Language {newLanguageId} diverged from {parentLanguage.Id}",
            SignificanceScore = 7
        };

        await _eventStore.AppendEvent(splitEvent);
    }

    private async Task EmitSoundChangeEvent(
        World world,
        LanguageModel language,
        string changeRule,
        int affectedLexemes)
    {
        var payload = JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            languageId = language.Id,
            changeRule,
            affectedLexemes,
            changeTick = world.CurrentTick
        }));

        var soundChangeEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = world.Id,
            SchemaVersion = 1,
            Tick = world.CurrentTick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "SoundChange",
            DomainLayer = "Language",
            EntityType = "Language",
            EntityId = language.Id,
            Payload = payload,
            PreviousHash = null,
            Hash = string.Empty,
            Description = $"Sound change '{changeRule}' applied to {language.Id}, affecting {affectedLexemes} words",
            SignificanceScore = 4
        };

        await _eventStore.AppendEvent(soundChangeEvent);
    }

    private async Task EmitBorrowingEvent(
        World world,
        LanguageModel receivingLanguage,
        string sourceLanguageId,
        string borrowedWord,
        string meaning)
    {
        var payload = JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            receivingLanguageId = receivingLanguage.Id,
            sourceLanguageId,
            borrowedWord,
            meaning,
            borrowingTick = world.CurrentTick
        }));

        var borrowingEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = world.Id,
            SchemaVersion = 1,
            Tick = world.CurrentTick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = "Borrowing",
            DomainLayer = "Language",
            EntityType = "Language",
            EntityId = receivingLanguage.Id,
            Payload = payload,
            PreviousHash = null,
            Hash = string.Empty,
            Description = $"Language {receivingLanguage.Id} borrowed '{borrowedWord}' from {sourceLanguageId}",
            SignificanceScore = 3
        };

        await _eventStore.AppendEvent(borrowingEvent);
    }
}
