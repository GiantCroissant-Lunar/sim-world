using System;
using System.Collections.Generic;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Language.Abstractions.Models;

/// <summary>
/// Script style or historical era for a glyph.
/// </summary>
public enum GlyphStyle
{
    Oracle,
    Seal,
    Clerical,
    Regular,
    Running,
    Cursive,
    Simplified
}

/// <summary>
/// Position of the radical within the character.
/// </summary>
public enum RadicalPosition
{
    Left,
    Right,
    Top,
    Bottom,
    Enclosure,
    Inside
}

/// <summary>
/// Type of glyph variant.
/// </summary>
public enum GlyphVariantType
{
    Regional,
    Historical,
    Stylistic
}

/// <summary>
/// Alternate form of a glyph.
/// </summary>
public sealed record GlyphVariant
{
    public required GlyphVariantType VariantType { get; init; }

    public required string GlyphCode { get; init; }
}

/// <summary>
/// Domain model for a CJK-style glyph representing a lexeme.
/// </summary>
public sealed record Glyph
{
    /// <summary>
    /// Unique identifier (e.g., "glyph_river_cjk_001").
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// ID of the lexeme this glyph represents.
    /// </summary>
    public required string LexemeId { get; init; }

    /// <summary>
    /// ID of the script system (e.g., "cjk_elvish").
    /// </summary>
    public required string ScriptId { get; init; }

    /// <summary>
    /// Semantic radical name (e.g., "WATER").
    /// </summary>
    public required string Radical { get; init; }

    /// <summary>
    /// Phonetic indicator component, if any.
    /// </summary>
    public string? PhoneticComponent { get; init; }

    /// <summary>
    /// Component IDs making up this glyph.
    /// </summary>
    public IReadOnlyList<string> Components { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Unicode code point (PUA: U+E000-U+F8FF).
    /// </summary>
    public required string GlyphCode { get; init; }

    /// <summary>
    /// Number of strokes in the character.
    /// </summary>
    public required int StrokeCount { get; init; }

    /// <summary>
    /// Script style or era.
    /// </summary>
    public required GlyphStyle Style { get; init; }

    /// <summary>
    /// ID of pre-reform glyph this was simplified from, if any.
    /// </summary>
    public string? SimplifiedFrom { get; init; }

    /// <summary>
    /// Simulation tick when glyph was created.
    /// </summary>
    public required CanonicalTick CreatedTick { get; init; }

    /// <summary>
    /// Position of the radical in the character.
    /// </summary>
    public RadicalPosition RadicalPosition { get; init; }

    /// <summary>
    /// Alternative forms of this glyph.
    /// </summary>
    public IReadOnlyList<GlyphVariant>? Variants { get; init; }

    /// <summary>
    /// Simple complexity heuristic based on stroke count.
    /// </summary>
    public bool IsComplex => StrokeCount >= 16;
}
