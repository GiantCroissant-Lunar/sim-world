using System;
using SimWorld.Language.Abstractions.Models;
using Generated = SimWorld.Abstractions.Generated;
using LanguageModel = SimWorld.Language.Abstractions.Models.Language;

namespace SimWorld.Language.Abstractions.Mapping;

/// <summary>
/// Default implementation of <see cref="ILanguageModelMapper"/> using Mapperly-generated mappers.
/// RFC-021: Schema-Driven Domain Model Architecture
/// </summary>
public sealed class LanguageModelMapper : ILanguageModelMapper
{
    private readonly LanguageMapper _languageMapper = new();
    private readonly LexemeMapper _lexemeMapper = new();
    private readonly OrthFormMapper _orthFormMapper = new();
    private readonly GlyphMapper _glyphMapper = new();
    private readonly SoundChangeRuleMapper _soundChangeRuleMapper = new();

    public LanguageModel ToDomain(Generated.LanguageDto dto)
    {
        if (dto is null) throw new ArgumentNullException(nameof(dto));
        return _languageMapper.ToDomain(dto);
    }

    public Generated.LanguageDto ToDto(LanguageModel model)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));
        return _languageMapper.ToDto(model);
    }

    public Lexeme ToDomain(Generated.LexemeDto dto)
    {
        if (dto is null) throw new ArgumentNullException(nameof(dto));
        return _lexemeMapper.ToDomain(dto);
    }

    public Generated.LexemeDto ToDto(Lexeme model)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));
        return _lexemeMapper.ToDto(model);
    }

    public OrthForm ToDomain(Generated.OrthFormDto dto)
    {
        if (dto is null) throw new ArgumentNullException(nameof(dto));
        return _orthFormMapper.ToDomain(dto);
    }

    public Generated.OrthFormDto ToDto(OrthForm model)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));
        return _orthFormMapper.ToDto(model);
    }

    public Glyph ToDomain(Generated.GlyphDto dto)
    {
        if (dto is null) throw new ArgumentNullException(nameof(dto));
        return _glyphMapper.ToDomain(dto);
    }

    public Generated.GlyphDto ToDto(Glyph model)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));
        return _glyphMapper.ToDto(model);
    }

    public SoundChangeRule ToDomain(Generated.SoundChangeRuleDto dto)
    {
        if (dto is null) throw new ArgumentNullException(nameof(dto));
        return _soundChangeRuleMapper.ToDomain(dto);
    }

    public Generated.SoundChangeRuleDto ToDto(SoundChangeRule model)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));
        return _soundChangeRuleMapper.ToDto(model);
    }
}
