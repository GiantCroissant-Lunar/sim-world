namespace SimWorld.Abstractions.Language.Models;

/// <summary>
/// Domain model for a semantic radical used in CJK-style glyphs.
/// </summary>
public sealed record Radical
{
    /// <summary>
    /// Unique identifier for the radical.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Display name of the radical (e.g., "water").
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Optional semantic meaning or gloss for the radical.
    /// </summary>
    public string? Meaning { get; init; }

    /// <summary>
    /// Typical stroke count for the radical.
    /// </summary>
    public int StrokeCount { get; init; }

    /// <summary>
    /// Optional canonical glyph code representing this radical.
    /// </summary>
    public string? GlyphCode { get; init; }

    /// <summary>
    /// Typical position of the radical within a composite glyph.
    /// </summary>
    public RadicalPosition DefaultPosition { get; init; } = RadicalPosition.Left;
}
