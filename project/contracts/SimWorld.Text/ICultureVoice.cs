namespace SimWorld.Text;

/// <summary>
/// Style of sentence structure for narratives.
/// </summary>
public enum SyntaxStyle
{
    /// <summary>
    /// Short, direct sentences.
    /// </summary>
    Terse,

    /// <summary>
    /// Standard prose.
    /// </summary>
    Balanced,

    /// <summary>
    /// Complex, decorated sentences.
    /// </summary>
    Ornate,

    /// <summary>
    /// Rhythmic, metaphor-heavy.
    /// </summary>
    Poetic,

    /// <summary>
    /// Formal, ritualistic language.
    /// </summary>
    Ceremonial
}

/// <summary>
/// Profile defining a culture's narrative style.
/// </summary>
public record CultureVoiceProfile
{
    /// <summary>
    /// Culture this profile belongs to.
    /// </summary>
    public required string CultureId { get; init; }

    /// <summary>
    /// Overall sentence structure style.
    /// </summary>
    public required SyntaxStyle SyntaxStyle { get; init; }

    /// <summary>
    /// Metaphor themes this culture favors.
    /// </summary>
    public required IReadOnlyList<string> PreferredMetaphors { get; init; }

    /// <summary>
    /// Formality level: 0.0 (casual) to 1.0 (ceremonial).
    /// </summary>
    public required double Formality { get; init; }

    /// <summary>
    /// Topics this culture emphasizes in narratives.
    /// </summary>
    public required IReadOnlyList<string> EmphasisTopics { get; init; }

    /// <summary>
    /// Topics this culture downplays or avoids.
    /// </summary>
    public IReadOnlyList<string>? AvoidedTopics { get; init; }

    /// <summary>
    /// Mapping of narrative type to grammar ID.
    /// </summary>
    public required IReadOnlyDictionary<string, string> NarrativeGrammars { get; init; }

    /// <summary>
    /// ID of parent voice profile to inherit from.
    /// </summary>
    public string? ParentVoiceId { get; init; }
}

/// <summary>
/// Defines culture-specific narrative styles and rhetoric.
/// </summary>
public interface ICultureVoice
{
    /// <summary>
    /// The culture this voice represents.
    /// </summary>
    string CultureId { get; }

    /// <summary>
    /// The voice profile configuration.
    /// </summary>
    CultureVoiceProfile Profile { get; }

    /// <summary>
    /// Get grammar overrides for this culture's voice.
    /// </summary>
    /// <returns>Dictionary of narrative type to grammar.</returns>
    IReadOnlyDictionary<string, TraceryGrammar> GetVoiceGrammars();

    /// <summary>
    /// Get the grammar ID for a specific narrative type.
    /// </summary>
    /// <param name="narrativeType">The type of narrative (e.g., "battle", "settlement").</param>
    /// <returns>Grammar ID, or null to use default.</returns>
    string? GetGrammarIdForNarrativeType(string narrativeType);
}

/// <summary>
/// Registry for culture voice profiles.
/// </summary>
public interface ICultureVoiceRegistry
{
    /// <summary>
    /// Get voice profile for a culture.
    /// </summary>
    /// <param name="cultureId">The culture ID.</param>
    /// <returns>The culture voice, or null if not found.</returns>
    ICultureVoice? GetVoice(string cultureId);

    /// <summary>
    /// Register a voice profile.
    /// </summary>
    /// <param name="voice">The voice to register.</param>
    void RegisterVoice(ICultureVoice voice);

    /// <summary>
    /// Get the default/neutral voice.
    /// </summary>
    /// <returns>The default voice.</returns>
    ICultureVoice GetDefaultVoice();

    /// <summary>
    /// List all registered culture IDs with voice profiles.
    /// </summary>
    /// <returns>All culture IDs with registered voices.</returns>
    IReadOnlyList<string> ListCultureIds();

    /// <summary>
    /// Check if a culture has a registered voice.
    /// </summary>
    /// <param name="cultureId">The culture ID to check.</param>
    /// <returns>True if the culture has a voice profile.</returns>
    bool HasVoice(string cultureId);
}
