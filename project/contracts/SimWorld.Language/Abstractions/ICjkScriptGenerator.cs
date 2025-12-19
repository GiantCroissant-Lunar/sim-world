using SimWorld.Language.Abstractions.Models;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Language.Abstractions;

/// <summary>
/// Generates and simplifies CJK-style glyphs for lexemes.
/// </summary>
public interface ICjkScriptGenerator
{
    /// <summary>
    /// Generates a new glyph for the specified lexeme in the given script.
    /// The implementation is responsible for assigning a stable glyph code
    /// and estimating stroke counts based on style.
    /// </summary>
    /// <param name="lexeme">Lexeme to generate a glyph for.</param>
    /// <param name="scriptId">Identifier of the script system (e.g., "cjk_elvish").</param>
    /// <param name="worldId">Identifier of the world, used for deterministic glyph codes.</param>
    /// <param name="style">Desired glyph style or historical era.</param>
    /// <param name="createdTick">Simulation tick when the glyph is created.</param>
    /// <returns>A new <see cref="Glyph"/> representing the generated character.</returns>
    Glyph GenerateGlyph(Lexeme lexeme, string scriptId, string worldId, GlyphStyle style, CanonicalTick createdTick);

    /// <summary>
    /// Creates a simplified descendant of an existing glyph, typically as part of
    /// a script reform that reduces stroke counts.
    /// </summary>
    /// <param name="original">Original glyph to simplify.</param>
    /// <param name="targetStrokeCount">Target approximate stroke count for the simplified glyph.</param>
    /// <param name="createdTick">Simulation tick when the simplified glyph is created.</param>
    /// <returns>A new <see cref="Glyph"/> representing the simplified glyph.</returns>
    Glyph SimplifyGlyph(Glyph original, int targetStrokeCount, CanonicalTick createdTick);
}
