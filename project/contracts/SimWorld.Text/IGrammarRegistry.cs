namespace SimWorld.Text;

/// <summary>
/// Represents a Tracery grammar definition.
/// </summary>
public record TraceryGrammar
{
    /// <summary>
    /// Unique grammar identifier.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Grammar version for migration tracking.
    /// </summary>
    public required int Version { get; init; }

    /// <summary>
    /// Human-readable description of grammar purpose.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Domain layer this grammar serves.
    /// </summary>
    public string? DomainLayer { get; init; }

    /// <summary>
    /// Tracery rules mapping symbols to expansions.
    /// </summary>
    public required IReadOnlyDictionary<string, IReadOnlyList<string>> Rules { get; init; }

    /// <summary>
    /// Custom modifier functions available in this grammar.
    /// </summary>
    public IReadOnlyList<string>? Modifiers { get; init; }

    /// <summary>
    /// Symbols that must be provided by caller before expansion.
    /// </summary>
    public IReadOnlyList<string>? RequiredSymbols { get; init; }

    /// <summary>
    /// Tags for categorization and filtering.
    /// </summary>
    public IReadOnlyList<string>? Tags { get; init; }

    /// <summary>
    /// ID of parent grammar to inherit rules from.
    /// </summary>
    public string? ParentGrammarId { get; init; }
}

/// <summary>
/// Registry for grammar definitions with versioning support.
/// </summary>
public interface IGrammarRegistry
{
    /// <summary>
    /// Get a grammar by ID, optionally at a specific version.
    /// </summary>
    /// <param name="grammarId">The grammar ID to retrieve.</param>
    /// <param name="version">Optional specific version; null for latest.</param>
    /// <returns>The grammar, or null if not found.</returns>
    TraceryGrammar? GetGrammar(string grammarId, int? version = null);

    /// <summary>
    /// Register a grammar definition.
    /// </summary>
    /// <param name="grammar">The grammar to register.</param>
    void RegisterGrammar(TraceryGrammar grammar);

    /// <summary>
    /// Get all grammars for a domain layer.
    /// </summary>
    /// <param name="domainLayer">The domain layer to filter by.</param>
    /// <returns>All grammars for the layer.</returns>
    IReadOnlyList<TraceryGrammar> GetGrammarsForLayer(string domainLayer);

    /// <summary>
    /// List all registered grammar IDs.
    /// </summary>
    /// <returns>All registered grammar IDs.</returns>
    IReadOnlyList<string> ListGrammarIds();

    /// <summary>
    /// Check if a grammar exists.
    /// </summary>
    /// <param name="grammarId">The grammar ID to check.</param>
    /// <returns>True if the grammar is registered.</returns>
    bool HasGrammar(string grammarId);

    /// <summary>
    /// Remove a grammar from the registry.
    /// </summary>
    /// <param name="grammarId">The grammar ID to remove.</param>
    /// <returns>True if the grammar was removed.</returns>
    bool RemoveGrammar(string grammarId);

    /// <summary>
    /// Get all versions of a grammar.
    /// </summary>
    /// <param name="grammarId">The grammar ID.</param>
    /// <returns>All versions of the grammar, ordered by version number.</returns>
    IReadOnlyList<TraceryGrammar> GetGrammarVersions(string grammarId);
}
