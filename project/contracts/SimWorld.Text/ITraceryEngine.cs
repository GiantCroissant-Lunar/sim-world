namespace SimWorld.Text;

/// <summary>
/// Result of grammar expansion including metadata for traceability.
/// </summary>
public record TraceryExpansionResult
{
    /// <summary>
    /// The expanded text.
    /// </summary>
    public required string Text { get; init; }

    /// <summary>
    /// ID of the grammar used for expansion.
    /// </summary>
    public required string GrammarId { get; init; }

    /// <summary>
    /// Version of the grammar used.
    /// </summary>
    public required int GrammarVersion { get; init; }

    /// <summary>
    /// Seed used for expansion (for reproducibility).
    /// </summary>
    public required TracerySeed Seed { get; init; }

    /// <summary>
    /// Expansion trace for debugging (which rules were chosen).
    /// Only populated when tracing is enabled.
    /// </summary>
    public IReadOnlyList<string>? ExpansionTrace { get; init; }

    /// <summary>
    /// Whether the expansion completed successfully.
    /// </summary>
    public bool IsSuccess => string.IsNullOrEmpty(Error);

    /// <summary>
    /// Error message if expansion failed.
    /// </summary>
    public string? Error { get; init; }
}

/// <summary>
/// Core grammar expansion engine with deterministic seeding.
/// </summary>
public interface ITraceryEngine
{
    /// <summary>
    /// Expand a grammar starting from the origin symbol.
    /// </summary>
    /// <param name="grammarId">The grammar to use.</param>
    /// <param name="seed">Deterministic seed for reproducible expansion.</param>
    /// <param name="symbols">External symbols to inject into grammar.</param>
    /// <returns>Expanded text and expansion metadata.</returns>
    TraceryExpansionResult Expand(
        string grammarId,
        TracerySeed seed,
        IReadOnlyDictionary<string, string>? symbols = null);

    /// <summary>
    /// Expand a specific rule within a grammar.
    /// </summary>
    /// <param name="grammarId">The grammar to use.</param>
    /// <param name="ruleName">The specific rule to expand (instead of origin).</param>
    /// <param name="seed">Deterministic seed for reproducible expansion.</param>
    /// <param name="symbols">External symbols to inject into grammar.</param>
    /// <returns>Expanded text and expansion metadata.</returns>
    TraceryExpansionResult ExpandRule(
        string grammarId,
        string ruleName,
        TracerySeed seed,
        IReadOnlyDictionary<string, string>? symbols = null);

    /// <summary>
    /// Expand raw grammar rules without using registered grammar.
    /// </summary>
    /// <param name="rules">Dictionary of rule name to expansion options.</param>
    /// <param name="startRule">Rule to start expansion from.</param>
    /// <param name="seed">Deterministic seed for reproducible expansion.</param>
    /// <returns>Expanded text and expansion metadata.</returns>
    TraceryExpansionResult ExpandRaw(
        IReadOnlyDictionary<string, IReadOnlyList<string>> rules,
        string startRule,
        TracerySeed seed);

    /// <summary>
    /// Check if a grammar is registered.
    /// </summary>
    /// <param name="grammarId">The grammar ID to check.</param>
    /// <returns>True if the grammar exists.</returns>
    bool HasGrammar(string grammarId);
}

/// <summary>
/// Options for grammar expansion.
/// </summary>
public record TraceryExpansionOptions
{
    /// <summary>
    /// Maximum expansion depth to prevent infinite recursion.
    /// </summary>
    public int MaxDepth { get; init; } = 100;

    /// <summary>
    /// Whether to collect expansion trace for debugging.
    /// </summary>
    public bool EnableTracing { get; init; } = false;

    /// <summary>
    /// Whether to throw on missing symbols or return placeholder.
    /// </summary>
    public bool StrictMode { get; init; } = false;

    /// <summary>
    /// Default options instance.
    /// </summary>
    public static TraceryExpansionOptions Default { get; } = new();
}
