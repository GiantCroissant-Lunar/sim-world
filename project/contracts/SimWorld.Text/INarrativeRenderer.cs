using SimWorld.Abstractions;

namespace SimWorld.Text;

/// <summary>
/// Detail level for narrative generation.
/// </summary>
public enum NarrativeDetail
{
    /// <summary>
    /// Single sentence summaries.
    /// </summary>
    Minimal,

    /// <summary>
    /// Paragraph-length descriptions.
    /// </summary>
    Standard,

    /// <summary>
    /// Multi-paragraph with context.
    /// </summary>
    Detailed,

    /// <summary>
    /// Full historical account style.
    /// </summary>
    Chronicle
}

/// <summary>
/// Context for narrative generation.
/// </summary>
public record NarrativeContext
{
    /// <summary>
    /// The culture whose "voice" to use for narration.
    /// If null, uses neutral/omniscient voice.
    /// </summary>
    public string? ObserverCultureId { get; init; }

    /// <summary>
    /// Detail level for narrative generation.
    /// </summary>
    public NarrativeDetail DetailLevel { get; init; } = NarrativeDetail.Standard;

    /// <summary>
    /// Calendar to use for date references.
    /// If null, uses canonical tick format.
    /// </summary>
    public string? CalendarId { get; init; }

    /// <summary>
    /// Additional context symbols to inject.
    /// </summary>
    public IReadOnlyDictionary<string, string>? AdditionalSymbols { get; init; }

    /// <summary>
    /// Seed for deterministic expansion.
    /// </summary>
    public required TracerySeed Seed { get; init; }
}

/// <summary>
/// Result of narrative rendering.
/// </summary>
public record NarrativeResult
{
    /// <summary>
    /// The generated narrative text.
    /// </summary>
    public required string Text { get; init; }

    /// <summary>
    /// Culture whose voice was used (null for neutral).
    /// </summary>
    public string? ObserverCultureId { get; init; }

    /// <summary>
    /// Detail level used.
    /// </summary>
    public required NarrativeDetail DetailLevel { get; init; }

    /// <summary>
    /// All Tracery expansions performed.
    /// </summary>
    public required IReadOnlyList<TraceryExpansionResult> Expansions { get; init; }

    /// <summary>
    /// Whether the narrative was successfully generated.
    /// </summary>
    public bool IsSuccess => string.IsNullOrEmpty(Error);

    /// <summary>
    /// Error message if generation failed.
    /// </summary>
    public string? Error { get; init; }
}

/// <summary>
/// Renders world events and causal chains into readable prose.
/// </summary>
public interface INarrativeRenderer
{
    /// <summary>
    /// Render a single event as prose.
    /// </summary>
    /// <param name="evt">The event to render.</param>
    /// <param name="context">Narrative generation context.</param>
    /// <returns>The rendered narrative.</returns>
    NarrativeResult RenderEvent(
        WorldEvent evt,
        NarrativeContext context);

    /// <summary>
    /// Render a causal chain as a connected narrative.
    /// </summary>
    /// <param name="chain">Events in the causal chain, ordered.</param>
    /// <param name="context">Narrative generation context.</param>
    /// <returns>The rendered narrative.</returns>
    NarrativeResult RenderCausalChain(
        IReadOnlyList<WorldEvent> chain,
        NarrativeContext context);

    /// <summary>
    /// Render a chronicle for an entity (region, culture, state).
    /// </summary>
    /// <param name="entityId">The entity to chronicle.</param>
    /// <param name="relevantEvents">Events relevant to the entity.</param>
    /// <param name="context">Narrative generation context.</param>
    /// <returns>The rendered chronicle.</returns>
    NarrativeResult RenderChronicle(
        string entityId,
        IReadOnlyList<WorldEvent> relevantEvents,
        NarrativeContext context);

    /// <summary>
    /// Check if a grammar exists for the given event type.
    /// </summary>
    /// <param name="eventType">The event type to check.</param>
    /// <returns>True if a narrative grammar exists.</returns>
    bool HasGrammarForEventType(string eventType);
}
