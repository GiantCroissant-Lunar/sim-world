using System;
using System.Collections.Generic;
using System.Linq;
using SimWorld.Abstractions.Language.Models;
using SimWorld.Abstractions.Time;
using Generated = SimWorld.Abstractions.Generated;

namespace SimWorld.Abstractions.Language;

/// <summary>
/// Mapping helpers between JSON-schema DTOs and language domain models.
/// </summary>
public static class LanguageMappings
{
    // LANGUAGE

    public static Language.Models.Language ToDomain(this Generated.LanguageDto dto)
    {
        if (dto is null) throw new ArgumentNullException(nameof(dto));
        if (dto.Phonemes is null) throw new ArgumentNullException(nameof(dto.Phonemes));

        var phonemes = new PhonemeInventory
        {
            Consonants = dto.Phonemes.Consonants ?? Array.Empty<string>(),
            Vowels = dto.Phonemes.Vowels ?? Array.Empty<string>(),
            Diphthongs = dto.Phonemes.Diphthongs ?? Array.Empty<string>()
        };

        var templates = (dto.SyllableTemplates ?? Array.Empty<Generated.Something>())
            .Select(s => new SyllableTemplate
            {
                Pattern = s.Pattern,
                Weight = s.Weight
            })
            .ToArray();

        return new Language.Models.Language
        {
            Id = dto.Id,
            Name = dto.Name,
            Family = dto.Family,
            ParentLanguageId = dto.ParentLanguageId,
            BranchTick = CanonicalTick.FromLong(dto.BranchTick),
            Phonemes = phonemes,
            SyllableTemplates = templates,
            LexemeIds = dto.LexemeIds ?? Array.Empty<string>(),
            ScriptIds = dto.ScriptIds ?? Array.Empty<string>(),
            CultureId = dto.CultureId,
            Status = dto.Status switch
            {
                Generated.Status.Living => LanguageStatus.Living,
                Generated.Status.Endangered => LanguageStatus.Endangered,
                Generated.Status.Extinct => LanguageStatus.Extinct,
                Generated.Status.Liturgical => LanguageStatus.Liturgical,
                Generated.Status.Constructed => LanguageStatus.Constructed,
                _ => throw new ArgumentOutOfRangeException(nameof(dto), dto.Status, "Unsupported language status value.")
            }
        };
    }

    public static Generated.LanguageDto ToDto(this Language.Models.Language model)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));

        var dto = new Generated.LanguageDto
        {
            Id = model.Id,
            Name = model.Name,
            Family = model.Family,
            ParentLanguageId = model.ParentLanguageId,
            BranchTick = model.BranchTick.Value,
            CultureId = model.CultureId,
            LexemeIds = (model.LexemeIds ?? Array.Empty<string>()).ToArray(),
            ScriptIds = (model.ScriptIds ?? Array.Empty<string>()).ToArray(),
            Status = model.Status switch
            {
                LanguageStatus.Living => Generated.Status.Living,
                LanguageStatus.Endangered => Generated.Status.Endangered,
                LanguageStatus.Extinct => Generated.Status.Extinct,
                LanguageStatus.Liturgical => Generated.Status.Liturgical,
                LanguageStatus.Constructed => Generated.Status.Constructed,
                _ => throw new ArgumentOutOfRangeException(nameof(model), model.Status, "Unsupported language status value.")
            },
            Phonemes = new Generated.Phonemes
            {
                Consonants = (model.Phonemes.Consonants ?? Array.Empty<string>()).ToArray(),
                Vowels = (model.Phonemes.Vowels ?? Array.Empty<string>()).ToArray(),
                Diphthongs = (model.Phonemes.Diphthongs ?? Array.Empty<string>()).ToArray()
            },
            SyllableTemplates = (model.SyllableTemplates ?? Array.Empty<SyllableTemplate>())
                .Select(t => new Generated.Something
                {
                    Pattern = t.Pattern,
                    Weight = t.Weight
                })
                .ToArray()
        };

        return dto;
    }

    // LEXEME

    public static Lexeme ToDomain(this Generated.LexemeDto dto)
    {
        if (dto is null) throw new ArgumentNullException(nameof(dto));

        return new Lexeme
        {
            Id = dto.Id,
            LanguageId = dto.LanguageId,
            Gloss = dto.Gloss,
            SemanticField = dto.SemanticField switch
            {
                Generated.SemanticField.Water => SemanticField.Water,
                Generated.SemanticField.Earth => SemanticField.Earth,
                Generated.SemanticField.Fire => SemanticField.Fire,
                Generated.SemanticField.Air => SemanticField.Air,
                Generated.SemanticField.Life => SemanticField.Life,
                Generated.SemanticField.Death => SemanticField.Death,
                Generated.SemanticField.Person => SemanticField.Person,
                Generated.SemanticField.Animal => SemanticField.Animal,
                Generated.SemanticField.Plant => SemanticField.Plant,
                Generated.SemanticField.Body => SemanticField.Body,
                Generated.SemanticField.Food => SemanticField.Food,
                Generated.SemanticField.Tool => SemanticField.Tool,
                Generated.SemanticField.Weapon => SemanticField.Weapon,
                Generated.SemanticField.Building => SemanticField.Building,
                Generated.SemanticField.Abstract => SemanticField.Abstract,
                Generated.SemanticField.Emotion => SemanticField.Emotion,
                Generated.SemanticField.Action => SemanticField.Action,
                Generated.SemanticField.Quantity => SemanticField.Quantity,
                Generated.SemanticField.Quality => SemanticField.Quality,
                Generated.SemanticField.Time => SemanticField.Time,
                Generated.SemanticField.Space => SemanticField.Space,
                Generated.SemanticField.Society => SemanticField.Society,
                Generated.SemanticField.Religion => SemanticField.Religion,
                Generated.SemanticField.Magic => SemanticField.Magic,
                _ => throw new ArgumentOutOfRangeException(nameof(dto), dto.SemanticField, "Unsupported semantic field value.")
            },
            PartOfSpeech = dto.PartOfSpeech switch
            {
                Generated.PartOfSpeech.Noun => PartOfSpeech.Noun,
                Generated.PartOfSpeech.Verb => PartOfSpeech.Verb,
                Generated.PartOfSpeech.Adjective => PartOfSpeech.Adjective,
                Generated.PartOfSpeech.Adverb => PartOfSpeech.Adverb,
                Generated.PartOfSpeech.Pronoun => PartOfSpeech.Pronoun,
                Generated.PartOfSpeech.Preposition => PartOfSpeech.Preposition,
                Generated.PartOfSpeech.Conjunction => PartOfSpeech.Conjunction,
                Generated.PartOfSpeech.Interjection => PartOfSpeech.Interjection,
                Generated.PartOfSpeech.Determiner => PartOfSpeech.Determiner,
                Generated.PartOfSpeech.Numeral => PartOfSpeech.Numeral,
                Generated.PartOfSpeech.Particle => PartOfSpeech.Particle,
                _ => throw new ArgumentOutOfRangeException(nameof(dto), dto.PartOfSpeech, "Unsupported part-of-speech value.")
            },
            AbstractPhonology = dto.AbstractPhonology,
            EtymologyId = dto.EtymologyId,
            CompoundComponents = dto.CompoundComponents,
            CreatedTick = CanonicalTick.FromLong(dto.CreatedTick),
            DerivationHistory = dto.DerivationHistory ?? Array.Empty<string>(),
            OrthFormIds = dto.OrthFormIds ?? Array.Empty<string>(),
            GlyphIds = dto.GlyphIds ?? Array.Empty<string>()
        };
    }

    public static Generated.LexemeDto ToDto(this Lexeme model)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));

        var dto = new Generated.LexemeDto
        {
            Id = model.Id,
            LanguageId = model.LanguageId,
            Gloss = model.Gloss,
            SemanticField = model.SemanticField switch
            {
                SemanticField.Water => Generated.SemanticField.Water,
                SemanticField.Earth => Generated.SemanticField.Earth,
                SemanticField.Fire => Generated.SemanticField.Fire,
                SemanticField.Air => Generated.SemanticField.Air,
                SemanticField.Life => Generated.SemanticField.Life,
                SemanticField.Death => Generated.SemanticField.Death,
                SemanticField.Person => Generated.SemanticField.Person,
                SemanticField.Animal => Generated.SemanticField.Animal,
                SemanticField.Plant => Generated.SemanticField.Plant,
                SemanticField.Body => Generated.SemanticField.Body,
                SemanticField.Food => Generated.SemanticField.Food,
                SemanticField.Tool => Generated.SemanticField.Tool,
                SemanticField.Weapon => Generated.SemanticField.Weapon,
                SemanticField.Building => Generated.SemanticField.Building,
                SemanticField.Abstract => Generated.SemanticField.Abstract,
                SemanticField.Emotion => Generated.SemanticField.Emotion,
                SemanticField.Action => Generated.SemanticField.Action,
                SemanticField.Quantity => Generated.SemanticField.Quantity,
                SemanticField.Quality => Generated.SemanticField.Quality,
                SemanticField.Time => Generated.SemanticField.Time,
                SemanticField.Space => Generated.SemanticField.Space,
                SemanticField.Society => Generated.SemanticField.Society,
                SemanticField.Religion => Generated.SemanticField.Religion,
                SemanticField.Magic => Generated.SemanticField.Magic,
                _ => throw new ArgumentOutOfRangeException(nameof(model), model.SemanticField, "Unsupported semantic field value.")
            },
            PartOfSpeech = model.PartOfSpeech switch
            {
                PartOfSpeech.Noun => Generated.PartOfSpeech.Noun,
                PartOfSpeech.Verb => Generated.PartOfSpeech.Verb,
                PartOfSpeech.Adjective => Generated.PartOfSpeech.Adjective,
                PartOfSpeech.Adverb => Generated.PartOfSpeech.Adverb,
                PartOfSpeech.Pronoun => Generated.PartOfSpeech.Pronoun,
                PartOfSpeech.Preposition => Generated.PartOfSpeech.Preposition,
                PartOfSpeech.Conjunction => Generated.PartOfSpeech.Conjunction,
                PartOfSpeech.Interjection => Generated.PartOfSpeech.Interjection,
                PartOfSpeech.Determiner => Generated.PartOfSpeech.Determiner,
                PartOfSpeech.Numeral => Generated.PartOfSpeech.Numeral,
                PartOfSpeech.Particle => Generated.PartOfSpeech.Particle,
                _ => throw new ArgumentOutOfRangeException(nameof(model), model.PartOfSpeech, "Unsupported part-of-speech value.")
            },
            AbstractPhonology = model.AbstractPhonology,
            EtymologyId = model.EtymologyId,
            CompoundComponents = model.CompoundComponents?.ToArray(),
            CreatedTick = model.CreatedTick.Value,
            DerivationHistory = (model.DerivationHistory ?? Array.Empty<string>()).ToArray(),
            OrthFormIds = (model.OrthFormIds ?? Array.Empty<string>()).ToArray(),
            GlyphIds = (model.GlyphIds ?? Array.Empty<string>()).ToArray()
        };

        return dto;
    }

    // ORTHFORM

    public static OrthForm ToDomain(this Generated.OrthFormDto dto)
    {
        if (dto is null) throw new ArgumentNullException(nameof(dto));

        return new OrthForm
        {
            Id = dto.Id,
            LexemeId = dto.LexemeId,
            ScriptId = dto.ScriptId,
            Surface = dto.Surface,
            DerivationChain = dto.DerivationChain ?? Array.Empty<string>(),
            CreatedTick = CanonicalTick.FromLong(dto.CreatedTick),
            Ipa = dto.Ipa
        };
    }

    public static Generated.OrthFormDto ToDto(this OrthForm model)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));

        return new Generated.OrthFormDto
        {
            Id = model.Id,
            LexemeId = model.LexemeId,
            ScriptId = model.ScriptId,
            Surface = model.Surface,
            DerivationChain = (model.DerivationChain ?? Array.Empty<string>()).ToArray(),
            CreatedTick = model.CreatedTick.Value,
            Ipa = model.Ipa
        };
    }

    // GLYPH

    public static Glyph ToDomain(this Generated.GlyphDto dto)
    {
        if (dto is null) throw new ArgumentNullException(nameof(dto));

        var variants = dto.Variants is null
            ? null
            : dto.Variants
                .Where(v => v is not null)
                .Select(v => new GlyphVariant
                {
                    GlyphCode = v.GlyphCode!,
                    VariantType = v.VariantType switch
                    {
                        Generated.VariantType.Historical => GlyphVariantType.Historical,
                        Generated.VariantType.Regional => GlyphVariantType.Regional,
                        Generated.VariantType.Stylistic => GlyphVariantType.Stylistic,
                        null => GlyphVariantType.Regional,
                        _ => throw new ArgumentOutOfRangeException(nameof(dto), v.VariantType, "Unsupported glyph variant type.")
                    }
                })
                .ToArray();

        return new Glyph
        {
            Id = dto.Id,
            LexemeId = dto.LexemeId,
            ScriptId = dto.ScriptId,
            Radical = dto.Radical,
            PhoneticComponent = dto.PhoneticComponent,
            Components = dto.Components ?? Array.Empty<string>(),
            GlyphCode = dto.GlyphCode,
            StrokeCount = (int)dto.StrokeCount,
            Style = dto.Style switch
            {
                Generated.Style.Oracle => GlyphStyle.Oracle,
                Generated.Style.Seal => GlyphStyle.Seal,
                Generated.Style.Clerical => GlyphStyle.Clerical,
                Generated.Style.Regular => GlyphStyle.Regular,
                Generated.Style.Running => GlyphStyle.Running,
                Generated.Style.Cursive => GlyphStyle.Cursive,
                Generated.Style.Simplified => GlyphStyle.Simplified,
                _ => throw new ArgumentOutOfRangeException(nameof(dto), dto.Style, "Unsupported glyph style value.")
            },
            SimplifiedFrom = dto.SimplifiedFrom,
            CreatedTick = CanonicalTick.FromLong(dto.CreatedTick),
            RadicalPosition = dto.RadicalPosition switch
            {
                Generated.RadicalPosition.Left => RadicalPosition.Left,
                Generated.RadicalPosition.Right => RadicalPosition.Right,
                Generated.RadicalPosition.Top => RadicalPosition.Top,
                Generated.RadicalPosition.Bottom => RadicalPosition.Bottom,
                Generated.RadicalPosition.Enclosure => RadicalPosition.Enclosure,
                Generated.RadicalPosition.Inside => RadicalPosition.Inside,
                null => RadicalPosition.Left,
                _ => throw new ArgumentOutOfRangeException(nameof(dto), dto.RadicalPosition, "Unsupported radical position value.")
            },
            Variants = variants
        };
    }

    public static Generated.GlyphDto ToDto(this Glyph model)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));

        var variants = model.Variants is null
            ? null
            : model.Variants
                .Select(v => new Generated.Variant
                {
                    GlyphCode = v.GlyphCode,
                    VariantType = v.VariantType switch
                    {
                        GlyphVariantType.Historical => Generated.VariantType.Historical,
                        GlyphVariantType.Regional => Generated.VariantType.Regional,
                        GlyphVariantType.Stylistic => Generated.VariantType.Stylistic,
                        _ => throw new ArgumentOutOfRangeException(nameof(model), v.VariantType, "Unsupported glyph variant type.")
                    }
                })
                .ToArray();

        return new Generated.GlyphDto
        {
            Id = model.Id,
            LexemeId = model.LexemeId,
            ScriptId = model.ScriptId,
            Radical = model.Radical,
            PhoneticComponent = model.PhoneticComponent,
            Components = (model.Components ?? Array.Empty<string>()).ToArray(),
            GlyphCode = model.GlyphCode,
            StrokeCount = model.StrokeCount,
            Style = model.Style switch
            {
                GlyphStyle.Oracle => Generated.Style.Oracle,
                GlyphStyle.Seal => Generated.Style.Seal,
                GlyphStyle.Clerical => Generated.Style.Clerical,
                GlyphStyle.Regular => Generated.Style.Regular,
                GlyphStyle.Running => Generated.Style.Running,
                GlyphStyle.Cursive => Generated.Style.Cursive,
                GlyphStyle.Simplified => Generated.Style.Simplified,
                _ => throw new ArgumentOutOfRangeException(nameof(model), model.Style, "Unsupported glyph style value.")
            },
            SimplifiedFrom = model.SimplifiedFrom,
            CreatedTick = model.CreatedTick.Value,
            RadicalPosition = model.RadicalPosition switch
            {
                RadicalPosition.Left => Generated.RadicalPosition.Left,
                RadicalPosition.Right => Generated.RadicalPosition.Right,
                RadicalPosition.Top => Generated.RadicalPosition.Top,
                RadicalPosition.Bottom => Generated.RadicalPosition.Bottom,
                RadicalPosition.Enclosure => Generated.RadicalPosition.Enclosure,
                RadicalPosition.Inside => Generated.RadicalPosition.Inside,
                _ => throw new ArgumentOutOfRangeException(nameof(model), model.RadicalPosition, "Unsupported radical position value.")
            },
            Variants = variants
        };
    }

    // SOUND CHANGE RULE

    public static SoundChangeRule ToDomain(this Generated.SoundChangeRuleDto dto)
    {
        if (dto is null) throw new ArgumentNullException(nameof(dto));

        return new SoundChangeRule
        {
            Id = dto.Id,
            Name = dto.Name,
            Pattern = dto.Pattern,
            Replacement = dto.Replacement,
            EnvironmentBefore = dto.EnvironmentBefore,
            EnvironmentAfter = dto.EnvironmentAfter,
            RequiredEra = dto.RequiredEra,
            RequiredFamily = dto.RequiredFamily,
            Probability = dto.Probability
        };
    }

    public static Generated.SoundChangeRuleDto ToDto(this SoundChangeRule model)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));

        return new Generated.SoundChangeRuleDto
        {
            Id = model.Id,
            Name = model.Name,
            Pattern = model.Pattern,
            Replacement = model.Replacement,
            EnvironmentBefore = model.EnvironmentBefore,
            EnvironmentAfter = model.EnvironmentAfter,
            RequiredEra = model.RequiredEra,
            RequiredFamily = model.RequiredFamily,
            Probability = model.Probability
        };
    }
}
