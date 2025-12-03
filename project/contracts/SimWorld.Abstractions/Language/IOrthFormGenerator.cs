using System.Collections.Generic;
using SimWorld.Abstractions.Language.Models;
using SimWorld.Abstractions.Time;

namespace SimWorld.Abstractions.Language;

public interface IOrthFormGenerator
{
    OrthForm Generate(
        Lexeme lexeme,
        string scriptId,
        CanonicalTick createdTick,
        IReadOnlyList<SoundChangeRule> rules);
}
