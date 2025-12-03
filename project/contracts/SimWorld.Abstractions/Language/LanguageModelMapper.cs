using System;
using SimWorld.Abstractions.Language.Models;
using Generated = SimWorld.Abstractions.Generated;
using LanguageModel = SimWorld.Abstractions.Language.Models.Language;

namespace SimWorld.Abstractions.Language;

/// <summary>
/// Default implementation of <see cref="ILanguageModelMapper"/> using <see cref="LanguageMappings"/>.
/// </summary>
public sealed class LanguageModelMapper : ILanguageModelMapper
{
    public LanguageModel ToDomain(Generated.LanguageDto dto)
    {
        if (dto is null) throw new ArgumentNullException(nameof(dto));
        return dto.ToDomain();
    }

    public Generated.LanguageDto ToDto(LanguageModel model)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));
        return model.ToDto();
    }

    public Lexeme ToDomain(Generated.LexemeDto dto)
    {
        if (dto is null) throw new ArgumentNullException(nameof(dto));
        return dto.ToDomain();
    }

    public Generated.LexemeDto ToDto(Lexeme model)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));
        return model.ToDto();
    }

    public OrthForm ToDomain(Generated.OrthFormDto dto)
    {
        if (dto is null) throw new ArgumentNullException(nameof(dto));
        return dto.ToDomain();
    }

    public Generated.OrthFormDto ToDto(OrthForm model)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));
        return model.ToDto();
    }

    public Glyph ToDomain(Generated.GlyphDto dto)
    {
        if (dto is null) throw new ArgumentNullException(nameof(dto));
        return dto.ToDomain();
    }

    public Generated.GlyphDto ToDto(Glyph model)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));
        return model.ToDto();
    }

    public SoundChangeRule ToDomain(Generated.SoundChangeRuleDto dto)
    {
        if (dto is null) throw new ArgumentNullException(nameof(dto));
        return dto.ToDomain();
    }

    public Generated.SoundChangeRuleDto ToDto(SoundChangeRule model)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));
        return model.ToDto();
    }
}
