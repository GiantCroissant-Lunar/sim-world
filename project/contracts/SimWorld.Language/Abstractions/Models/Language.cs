using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Language.Abstractions.Models;

/// <summary>
/// Status of a language in the simulation.
/// </summary>
public enum LanguageStatus
{
    Living,
    Endangered,
    Extinct,
    Liturgical,
    Constructed
}

/// <summary>
/// Inventory of phonemes for a language.
/// </summary>
public sealed record PhonemeInventory
{
    public required IReadOnlyList<string> Consonants { get; init; }

    public required IReadOnlyList<string> Vowels { get; init; }

    public IReadOnlyList<string> Diphthongs { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Syllable structure template with probability weight.
/// </summary>
public sealed record SyllableTemplate
{
    public required string Pattern { get; init; }

    public required double Weight { get; init; }
}

/// <summary>
/// Domain model for a language with phoneme inventory and metadata.
/// </summary>
[SuppressMessage("Naming", "CA1724:Type names should not match namespaces", Justification = "Domain model name is intentional.")]
public sealed record Language
{
    /// <summary>
    /// Unique identifier for the language (e.g., "lang_proto_elvish").
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Human-readable name of the language (e.g., "Proto-Elvish").
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Language family name (e.g., "Elvish").
    /// </summary>
    public required string Family { get; init; }

    /// <summary>
    /// ID of parent language, null for proto-languages.
    /// </summary>
    public string? ParentLanguageId { get; init; }

    /// <summary>
    /// Simulation tick when this language branched from its parent.
    /// </summary>
    public required CanonicalTick BranchTick { get; init; }

    /// <summary>
    /// Phoneme inventory of the language.
    /// </summary>
    public required PhonemeInventory Phonemes { get; init; }

    /// <summary>
    /// Allowed syllable patterns with probability weights.
    /// </summary>
    public required IReadOnlyList<SyllableTemplate> SyllableTemplates { get; init; }

    /// <summary>
    /// List of lexeme IDs belonging to this language.
    /// </summary>
    public IReadOnlyList<string> LexemeIds { get; init; } = Array.Empty<string>();

    /// <summary>
    /// List of script IDs used by this language.
    /// </summary>
    public IReadOnlyList<string> ScriptIds { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Primary culture associated with this language.
    /// </summary>
    public string? CultureId { get; init; }

    /// <summary>
    /// Current status of the language.
    /// </summary>
    public required LanguageStatus Status { get; init; }

    /// <summary>
    /// True if this language has no parent and is therefore a proto-language.
    /// </summary>
    public bool IsProtoLanguage => ParentLanguageId is null;
}
