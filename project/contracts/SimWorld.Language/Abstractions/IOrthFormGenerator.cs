using System.Collections.Generic;
using SimWorld.Language.Abstractions.Models;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Language.Abstractions;

/// <summary>
/// Generates Latin-style orthographic forms for lexemes.
/// </summary>
public interface IOrthFormGenerator
{
    /// <summary>
    /// Generates an orthographic form for a lexeme by applying sound change rules.
    /// </summary>
    /// <param name="lexeme">The lexeme to generate an orthographic form for.</param>
    /// <param name="scriptId">Identifier of the script system.</param>
    /// <param name="createdTick">Simulation tick when the form is created.</param>
    /// <param name="rules">Sound change rules to apply.</param>
    /// <returns>A new <see cref="OrthForm"/> representing the surface form.</returns>
    OrthForm Generate(
        Lexeme lexeme,
        string scriptId,
        CanonicalTick createdTick,
        IReadOnlyList<SoundChangeRule> rules);
}
