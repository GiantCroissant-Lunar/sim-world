using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Language.Models;
using SimWorld.Abstractions.Time;
using SimWorld.Core.Events.Materialization;

namespace SimWorld.Projectors;

/// <summary>
/// Materialized view of a language for projection.
/// </summary>
public sealed record MaterializedLanguage
{
    /// <summary>
    /// Unique identifier for the language.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Human-readable name of the language.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Language family name.
    /// </summary>
    public required string Family { get; init; }

    /// <summary>
    /// ID of parent language (null for proto-languages).
    /// </summary>
    public string? ParentLanguageId { get; init; }

    /// <summary>
    /// Simulation tick when this language branched from its parent.
    /// </summary>
    public required CanonicalTick BranchTick { get; init; }

    /// <summary>
    /// Current status of the language.
    /// </summary>
    public required LanguageStatus Status { get; init; }

    /// <summary>
    /// Primary culture associated with this language.
    /// </summary>
    public string? CultureId { get; init; }

    /// <summary>
    /// IDs of child languages that split from this one.
    /// </summary>
    public IReadOnlyList<string> ChildLanguageIds { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Number of lexemes in this language.
    /// </summary>
    public int LexemeCount { get; init; }

    /// <summary>
    /// Sound change rules applied to this language.
    /// </summary>
    public IReadOnlyList<string> AppliedSoundChanges { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Scripts used by this language.
    /// </summary>
    public IReadOnlyList<string> ScriptIds { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Estimated number of speakers.
    /// </summary>
    public long SpeakerCount { get; init; }

    /// <summary>
    /// Tick when the language went extinct (if applicable).
    /// </summary>
    public CanonicalTick? ExtinctTick { get; init; }

    /// <summary>
    /// Schema version for migration support.
    /// </summary>
    public int SchemaVersion { get; init; } = 1;
}

/// <summary>
/// Projects language-related events into materialized language state.
/// Handles LanguageSplit, SoundShift, SemanticDrift, Borrowing, and ScriptReform events.
/// </summary>
public sealed class LanguageProjector : IEventProjector
{
    /// <summary>
    /// Collection name for languages in the projection context.
    /// </summary>
    public const string CollectionName = "languages";

    private static readonly HashSet<string> EventTypes = new(StringComparer.Ordinal)
    {
        "LanguageSplit",
        "SoundShift",
        "SemanticDrift",
        "Borrowing",
        "ScriptReform",
        "LanguageExtinction",
        "LanguageRevival",
        "LexemeAdded"
    };

    /// <inheritdoc />
    public IReadOnlySet<string> HandledEventTypes => EventTypes;

    /// <inheritdoc />
    public string DomainLayer => "Language";

    /// <inheritdoc />
    public async Task ApplyAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken = default)
    {
        if (evt is null) throw new ArgumentNullException(nameof(evt));
        if (context is null) throw new ArgumentNullException(nameof(context));

        cancellationToken.ThrowIfCancellationRequested();

        switch (evt.EventType)
        {
            case "LanguageSplit":
                await HandleLanguageSplitAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "SoundShift":
                await HandleSoundShiftAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "SemanticDrift":
                await HandleSemanticDriftAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "Borrowing":
                await HandleBorrowingAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "ScriptReform":
                await HandleScriptReformAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "LanguageExtinction":
                await HandleLanguageExtinctionAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "LanguageRevival":
                await HandleLanguageRevivalAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
            case "LexemeAdded":
                await HandleLexemeAddedAsync(evt, context, cancellationToken).ConfigureAwait(false);
                break;
        }
    }

    /// <inheritdoc />
    public async Task RebuildAsync(
        IAsyncEnumerable<WorldEvent> events,
        CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;
    }

    private async Task HandleLanguageSplitAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var payload = evt.Payload.RootElement;

        var parentLanguageId = GetStringProperty(payload, "parentLanguageId") ?? GetStringProperty(payload, "ParentLanguageId");
        var childLanguageId = GetStringProperty(payload, "childLanguageId") ?? GetStringProperty(payload, "ChildLanguageId") ?? evt.EntityId;
        var name = GetStringProperty(payload, "name") ?? GetStringProperty(payload, "Name") ?? $"Language_{childLanguageId}";
        var family = GetStringProperty(payload, "family") ?? GetStringProperty(payload, "Family") ?? "Unknown";
        var cultureId = GetStringProperty(payload, "cultureId") ?? GetStringProperty(payload, "CultureId");

        // If we have a parent, inherit family from it
        if (!string.IsNullOrEmpty(parentLanguageId))
        {
            var parent = await context.GetAsync<MaterializedLanguage>(CollectionName, parentLanguageId, cancellationToken)
                .ConfigureAwait(false);

            if (parent is not null)
            {
                family = parent.Family;

                // Update parent to include child
                var childIds = new List<string>(parent.ChildLanguageIds) { childLanguageId };
                var updatedParent = parent with { ChildLanguageIds = childIds };
                await context.UpsertAsync(CollectionName, updatedParent, cancellationToken).ConfigureAwait(false);
            }
        }

        var childLanguage = new MaterializedLanguage
        {
            Id = childLanguageId,
            Name = name,
            Family = family,
            ParentLanguageId = parentLanguageId,
            BranchTick = CanonicalTick.FromLong(evt.Tick),
            Status = LanguageStatus.Living,
            CultureId = cultureId,
            SpeakerCount = GetLongProperty(payload, "initialSpeakers") ?? 1000
        };

        await context.UpsertAsync(CollectionName, childLanguage, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandleSoundShiftAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var language = await context.GetAsync<MaterializedLanguage>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (language is null)
        {
            return;
        }

        var payload = evt.Payload.RootElement;
        var ruleId = GetStringProperty(payload, "ruleId") ?? GetStringProperty(payload, "RuleId");
        var pattern = GetStringProperty(payload, "pattern") ?? GetStringProperty(payload, "Pattern");

        var ruleDescription = ruleId ?? pattern ?? "Unknown sound shift";

        var soundChanges = new List<string>(language.AppliedSoundChanges) { ruleDescription };
        var updated = language with { AppliedSoundChanges = soundChanges };

        await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandleSemanticDriftAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        // Semantic drift affects lexemes, not the language itself
        // The language projector can track the count of semantic drift events if needed
        await Task.CompletedTask;
    }

    private async Task HandleBorrowingAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var language = await context.GetAsync<MaterializedLanguage>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (language is null)
        {
            return;
        }

        // Borrowing adds a lexeme to the language
        var updated = language with { LexemeCount = language.LexemeCount + 1 };
        await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandleScriptReformAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var language = await context.GetAsync<MaterializedLanguage>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (language is null)
        {
            return;
        }

        var payload = evt.Payload.RootElement;
        var newScriptId = GetStringProperty(payload, "newScriptId") ?? GetStringProperty(payload, "NewScriptId");

        if (!string.IsNullOrEmpty(newScriptId) && !language.ScriptIds.Contains(newScriptId))
        {
            var scripts = new List<string>(language.ScriptIds) { newScriptId };
            var updated = language with { ScriptIds = scripts };
            await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task HandleLanguageExtinctionAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var language = await context.GetAsync<MaterializedLanguage>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (language is null)
        {
            return;
        }

        var updated = language with
        {
            Status = LanguageStatus.Extinct,
            SpeakerCount = 0,
            ExtinctTick = CanonicalTick.FromLong(evt.Tick)
        };

        await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandleLanguageRevivalAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var language = await context.GetAsync<MaterializedLanguage>(CollectionName, evt.EntityId, cancellationToken)
            .ConfigureAwait(false);

        if (language is null)
        {
            return;
        }

        var payload = evt.Payload.RootElement;
        var newSpeakers = GetLongProperty(payload, "speakerCount") ?? GetLongProperty(payload, "SpeakerCount") ?? 100;

        var updated = language with
        {
            Status = LanguageStatus.Living,
            SpeakerCount = newSpeakers,
            ExtinctTick = null
        };

        await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandleLexemeAddedAsync(
        WorldEvent evt,
        IProjectionContext context,
        CancellationToken cancellationToken)
    {
        var payload = evt.Payload.RootElement;
        var languageId = GetStringProperty(payload, "languageId") ?? GetStringProperty(payload, "LanguageId") ?? evt.EntityId;

        var language = await context.GetAsync<MaterializedLanguage>(CollectionName, languageId, cancellationToken)
            .ConfigureAwait(false);

        if (language is null)
        {
            return;
        }

        var updated = language with { LexemeCount = language.LexemeCount + 1 };
        await context.UpsertAsync(CollectionName, updated, cancellationToken).ConfigureAwait(false);
    }

    private static string? GetStringProperty(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String)
        {
            return prop.GetString();
        }
        return null;
    }

    private static long? GetLongProperty(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.Number)
        {
            return prop.GetInt64();
        }
        return null;
    }
}
