using SimWorld.Abstractions.Language.Models;
using Generated = SimWorld.Abstractions.Generated;
using LanguageModel = SimWorld.Abstractions.Language.Models.Language;

namespace SimWorld.Abstractions.Language;

/// <summary>
/// Abstraction for mapping between language DTOs and domain models.
/// </summary>
public interface ILanguageModelMapper
{
    LanguageModel ToDomain(Generated.LanguageDto dto);

    Generated.LanguageDto ToDto(LanguageModel model);

    Lexeme ToDomain(Generated.LexemeDto dto);

    Generated.LexemeDto ToDto(Lexeme model);

    OrthForm ToDomain(Generated.OrthFormDto dto);

    Generated.OrthFormDto ToDto(OrthForm model);

    Glyph ToDomain(Generated.GlyphDto dto);

    Generated.GlyphDto ToDto(Glyph model);

    SoundChangeRule ToDomain(Generated.SoundChangeRuleDto dto);

    Generated.SoundChangeRuleDto ToDto(SoundChangeRule model);
}
