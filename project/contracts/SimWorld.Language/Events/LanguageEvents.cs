namespace SimWorld.Language.Events;

/// <summary>
/// Language domain event type constants.
/// Defines all domain-specific event types for the Language domain per RFC-022 domain-sliced organization.
/// </summary>
public static class LanguageEventTypes
{
    /// <summary>
    /// Primordial vocabulary has been created for the world.
    /// Domain: Language, Entity: PrimordialLexeme
    /// </summary>
    public const string PrimordialVocabularyCreated = "PrimordialVocabularyCreated";

    /// <summary>
    /// A new language emerged from a proto-language.
    /// Domain: Language, Entity: Language
    /// </summary>
    public const string LanguageEmergence = "LanguageEmergence";

    /// <summary>
    /// A language split into daughter languages.
    /// Domain: Language, Entity: Language
    /// </summary>
    public const string LanguageSplit = "LanguageSplit";

    /// <summary>
    /// A sound change rule has been applied.
    /// Domain: Language, Entity: Language
    /// </summary>
    public const string SoundShift = "SoundShift";

    /// <summary>
    /// A new lexeme has been derived.
    /// Domain: Language, Entity: Lexeme
    /// </summary>
    public const string LexemeDerivation = "LexemeDerivation";

    /// <summary>
    /// A word has been borrowed from another language.
    /// Domain: Language, Entity: Lexeme
    /// </summary>
    public const string LoanWord = "LoanWord";

    /// <summary>
    /// A new script has been created or reformed.
    /// Domain: Language, Entity: Script
    /// </summary>
    public const string ScriptReform = "ScriptReform";

    /// <summary>
    /// A new glyph has been created.
    /// Domain: Language, Entity: Glyph
    /// </summary>
    public const string GlyphCreated = "GlyphCreated";

    /// <summary>
    /// A language has gone extinct.
    /// Domain: Language, Entity: Language
    /// </summary>
    public const string LanguageExtinction = "LanguageExtinction";

    /// <summary>
    /// Languages merged into a creole or pidgin.
    /// Domain: Language, Entity: Language
    /// </summary>
    public const string LanguageMerge = "LanguageMerge";
}

/// <summary>
/// Event payload for primordial vocabulary created event.
/// </summary>
public record PrimordialVocabularyCreatedPayload
{
    /// <summary>
    /// Number of lexemes created.
    /// </summary>
    public required int LexemeCount { get; init; }

    /// <summary>
    /// IDs of the created primordial lexemes.
    /// </summary>
    public IReadOnlyList<string>? LexemeIds { get; init; }

    /// <summary>
    /// Semantic categories covered.
    /// </summary>
    public IReadOnlyList<string>? SemanticCategories { get; init; }
}

/// <summary>
/// Event payload for language emergence event.
/// </summary>
public record LanguageEmergencePayload
{
    /// <summary>
    /// ID of the new language.
    /// </summary>
    public required string LanguageId { get; init; }

    /// <summary>
    /// Name of the language.
    /// </summary>
    public required string LanguageName { get; init; }

    /// <summary>
    /// ID of the parent/proto-language if any.
    /// </summary>
    public string? ParentLanguageId { get; init; }

    /// <summary>
    /// Culture ID that speaks this language.
    /// </summary>
    public string? CultureId { get; init; }

    /// <summary>
    /// Region where the language emerged.
    /// </summary>
    public string? OriginRegionId { get; init; }
}

/// <summary>
/// Event payload for language split event.
/// </summary>
public record LanguageSplitPayload
{
    /// <summary>
    /// ID of the parent language.
    /// </summary>
    public required string ParentLanguageId { get; init; }

    /// <summary>
    /// IDs of the daughter languages.
    /// </summary>
    public required IReadOnlyList<string> DaughterLanguageIds { get; init; }

    /// <summary>
    /// Cause of the split (e.g., "geographic_isolation", "political_division").
    /// </summary>
    public string? Cause { get; init; }
}

/// <summary>
/// Event payload for sound shift event.
/// </summary>
public record SoundShiftPayload
{
    /// <summary>
    /// ID of the affected language.
    /// </summary>
    public required string LanguageId { get; init; }

    /// <summary>
    /// ID of the sound change rule.
    /// </summary>
    public required string RuleId { get; init; }

    /// <summary>
    /// Phonological notation of the change (e.g., "p > b / V_V").
    /// </summary>
    public required string Notation { get; init; }

    /// <summary>
    /// IDs of lexemes affected by this sound change.
    /// </summary>
    public IReadOnlyList<string>? AffectedLexemeIds { get; init; }

    /// <summary>
    /// Number of affected lexemes.
    /// </summary>
    public int? AffectedLexemeCount { get; init; }
}

/// <summary>
/// Event payload for lexeme derivation event.
/// </summary>
public record LexemeDerivationPayload
{
    /// <summary>
    /// ID of the new derived lexeme.
    /// </summary>
    public required string NewLexemeId { get; init; }

    /// <summary>
    /// ID of the source lexeme.
    /// </summary>
    public required string SourceLexemeId { get; init; }

    /// <summary>
    /// Type of derivation (e.g., "compounding", "affixation", "semantic_shift").
    /// </summary>
    public required string DerivationType { get; init; }

    /// <summary>
    /// Language in which the derivation occurred.
    /// </summary>
    public string? LanguageId { get; init; }
}

/// <summary>
/// Event payload for loan word event.
/// </summary>
public record LoanWordPayload
{
    /// <summary>
    /// ID of the borrowed lexeme.
    /// </summary>
    public required string LexemeId { get; init; }

    /// <summary>
    /// ID of the source language.
    /// </summary>
    public required string SourceLanguageId { get; init; }

    /// <summary>
    /// ID of the target language.
    /// </summary>
    public required string TargetLanguageId { get; init; }

    /// <summary>
    /// Original form in the source language.
    /// </summary>
    public required string OriginalForm { get; init; }

    /// <summary>
    /// Adapted form in the target language.
    /// </summary>
    public required string AdaptedForm { get; init; }

    /// <summary>
    /// Semantic domain of the borrowed word.
    /// </summary>
    public string? SemanticDomain { get; init; }
}

/// <summary>
/// Event payload for script reform event.
/// </summary>
public record ScriptReformPayload
{
    /// <summary>
    /// ID of the script.
    /// </summary>
    public required string ScriptId { get; init; }

    /// <summary>
    /// ID of the language using this script.
    /// </summary>
    public required string LanguageId { get; init; }

    /// <summary>
    /// Type of reform (e.g., "simplification", "standardization", "new_characters").
    /// </summary>
    public required string ReformType { get; init; }

    /// <summary>
    /// Number of characters/glyphs affected.
    /// </summary>
    public int? AffectedGlyphCount { get; init; }

    /// <summary>
    /// Culture or authority that initiated the reform.
    /// </summary>
    public string? InitiatedByCultureId { get; init; }
}

/// <summary>
/// Event payload for glyph created event.
/// </summary>
public record GlyphCreatedPayload
{
    /// <summary>
    /// ID of the new glyph.
    /// </summary>
    public required string GlyphId { get; init; }

    /// <summary>
    /// ID of the associated lexeme.
    /// </summary>
    public required string LexemeId { get; init; }

    /// <summary>
    /// Visual representation (SVG path or similar).
    /// </summary>
    public string? SvgPath { get; init; }

    /// <summary>
    /// Number of strokes.
    /// </summary>
    public int? StrokeCount { get; init; }

    /// <summary>
    /// Semantic radicals/components.
    /// </summary>
    public IReadOnlyList<string>? Radicals { get; init; }
}
