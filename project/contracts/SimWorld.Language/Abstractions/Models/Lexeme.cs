using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Language.Abstractions.Models;

/// <summary>
/// Semantic category for lexemes.
/// </summary>
public enum SemanticField
{
    Water,
    Earth,
    Fire,
    Air,
    Life,
    Death,
    Person,
    Animal,
    Plant,
    Body,
    Food,
    Tool,
    Weapon,
    Building,
    Abstract,
    Emotion,
    Action,
    Quantity,
    Quality,
    Time,
    Space,
    Society,
    Religion,
    Magic
}

/// <summary>
/// Grammatical part of speech.
/// </summary>
public enum PartOfSpeech
{
    Noun,
    Verb,
    Adjective,
    Adverb,
    Pronoun,
    Preposition,
    Conjunction,
    Interjection,
    Determiner,
    Numeral,
    Particle
}

/// <summary>
/// Domain model for a lexeme with abstract phonology and etymology tracking.
/// </summary>
public sealed record Lexeme
{
    private static readonly Regex AbstractPhonologyPattern = new(
        @"^[a-zɾʃʒθðŋɲjwxaeiouáéíóúàèìòùâêîôûäëïöüæœ]+$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// Unique identifier for the lexeme (e.g., "lex_river_proto_001").
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// ID of the language this lexeme belongs to.
    /// </summary>
    public required string LanguageId { get; init; }

    /// <summary>
    /// Gloss or meaning of the lexeme (e.g., "river").
    /// </summary>
    public required string Gloss { get; init; }

    /// <summary>
    /// Semantic category this lexeme belongs to.
    /// </summary>
    public required SemanticField SemanticField { get; init; }

    /// <summary>
    /// Grammatical part of speech.
    /// </summary>
    public required PartOfSpeech PartOfSpeech { get; init; }

    /// <summary>
    /// Abstract phonological form (language-independent underlying representation).
    /// </summary>
    public required string AbstractPhonology { get; init; }

    /// <summary>
    /// Parent lexeme for etymology tracking (null for proto-forms, can point to primordial lexemes).
    /// </summary>
    public string? EtymologyId { get; init; }

    /// <summary>
    /// Component lexeme IDs for compound words (null or empty for non-compound words).
    /// </summary>
    public IReadOnlyList<string>? CompoundComponents { get; init; }

    /// <summary>
    /// Simulation tick when this lexeme was created.
    /// </summary>
    public required CanonicalTick CreatedTick { get; init; }

    /// <summary>
    /// List of sound change rule IDs applied to this lexeme.
    /// </summary>
    public IReadOnlyList<string> DerivationHistory { get; init; } = Array.Empty<string>();

    /// <summary>
    /// List of OrthForm IDs (Latin-style renderings).
    /// </summary>
    public IReadOnlyList<string> OrthFormIds { get; init; } = Array.Empty<string>();

    /// <summary>
    /// List of Glyph IDs (CJK-style renderings).
    /// </summary>
    public IReadOnlyList<string> GlyphIds { get; init; } = Array.Empty<string>();

    /// <summary>
    /// True if this lexeme is a compound (has two or more components).
    /// </summary>
    public bool IsCompound => CompoundComponents is { Count: >= 2 };

    /// <summary>
    /// Validates whether the abstract phonology string matches the expected pattern.
    /// </summary>
    public bool IsAbstractPhonologyValid =>
        !string.IsNullOrWhiteSpace(AbstractPhonology) &&
        AbstractPhonologyPattern.IsMatch(AbstractPhonology);
}
