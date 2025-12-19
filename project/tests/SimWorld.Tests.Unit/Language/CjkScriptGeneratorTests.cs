using System;
using Plate.TimeDete.Time.Primitives;
using SimWorld.Language.Abstractions.Models;
using SimWorld.Core.Services;
using Xunit;
using AbstractionsCanonicalTick = Plate.TimeDete.Time.Primitives.CanonicalTick;

namespace SimWorld.Tests.Unit.Language;

public sealed class CjkScriptGeneratorTests
{
    private static Lexeme CreateLexeme(string id, SemanticField field, string abstractPhonology = "lin")
    {
        return new Lexeme
        {
            Id = id,
            LanguageId = "lang_test",
            Gloss = "test",
            SemanticField = field,
            PartOfSpeech = PartOfSpeech.Noun,
            AbstractPhonology = abstractPhonology,
            EtymologyId = null,
            CompoundComponents = null,
            CreatedTick = AbstractionsCanonicalTick.FromLong(0),
            DerivationHistory = Array.Empty<string>(),
            OrthFormIds = Array.Empty<string>(),
            GlyphIds = Array.Empty<string>()
        };
    }

    [Theory]
    [InlineData(SemanticField.Water, "WATER")]
    [InlineData(SemanticField.Fire, "FIRE")]
    [InlineData(SemanticField.Person, "PERSON")]
    [InlineData(SemanticField.Tool, "TOOL")]
    [InlineData(SemanticField.Magic, "MAGIC")]
    [InlineData(SemanticField.Abstract, "ABSTRACT")]
    public void GenerateGlyph_Chooses_Radical_Based_On_SemanticField(SemanticField field, string expectedRadical)
    {
        var generator = new CjkScriptGenerator();
        var lexeme = CreateLexeme("lex_radical", field);
        var tick = AbstractionsCanonicalTick.FromLong(0);

        var glyph = generator.GenerateGlyph(lexeme, "cjk_test", "world_radical", GlyphStyle.Regular, tick);

        Assert.Equal(expectedRadical, glyph.Radical);
    }

    [Fact]
    public void GenerateGlyph_Produces_Stable_GlyphCode_For_Same_Input()
    {
        var generator = new CjkScriptGenerator();
        var lexeme = CreateLexeme("lex_stable", SemanticField.Water);
        var tick = AbstractionsCanonicalTick.FromLong(0);

        var glyph1 = generator.GenerateGlyph(lexeme, "cjk_test", "world1", GlyphStyle.Regular, tick);
        var glyph2 = generator.GenerateGlyph(lexeme, "cjk_test", "world1", GlyphStyle.Regular, tick);

        Assert.Equal(glyph1.GlyphCode, glyph2.GlyphCode);
    }

    [Fact]
    public void GenerateGlyph_Produces_Different_GlyphCodes_For_Different_Keys()
    {
        var generator = new CjkScriptGenerator();
        var lexemeA = CreateLexeme("lex_a", SemanticField.Water);
        var lexemeB = CreateLexeme("lex_b", SemanticField.Water);
        var tick = AbstractionsCanonicalTick.FromLong(0);

        var glyphA = generator.GenerateGlyph(lexemeA, "cjk_test", "world_pua", GlyphStyle.Regular, tick);
        var glyphB = generator.GenerateGlyph(lexemeB, "cjk_test", "world_pua", GlyphStyle.Regular, tick);

        Assert.NotEqual(glyphA.GlyphCode, glyphB.GlyphCode);
    }

    [Fact]
    public void GenerateGlyph_StrokeCount_Depends_On_Style_And_Phonology_Length()
    {
        var generator = new CjkScriptGenerator();
        // Length 6 -> complexity 6 -> extra = 3
        var lexeme = CreateLexeme("lex_strokes", SemanticField.Abstract, abstractPhonology: "abcdef");
        var tick = AbstractionsCanonicalTick.FromLong(0);

        var regularGlyph = generator.GenerateGlyph(lexeme, "cjk_test", "world_strokes", GlyphStyle.Regular, tick);
        var cursiveGlyph = generator.GenerateGlyph(lexeme, "cjk_test", "world_strokes", GlyphStyle.Cursive, tick);

        // Regular: base 12 + extra 3 = 15
        Assert.Equal(15, regularGlyph.StrokeCount);
        // Cursive: base 8 + extra 3 = 11
        Assert.Equal(11, cursiveGlyph.StrokeCount);
    }

    [Fact]
    public void SimplifyGlyph_Reduces_StrokeCount_And_Sets_SimplifiedFrom()
    {
        var generator = new CjkScriptGenerator();
        var lexeme = CreateLexeme("lex_simplify", SemanticField.Water);
        var tick = AbstractionsCanonicalTick.FromLong(0);

        var original = generator.GenerateGlyph(lexeme, "cjk_test", "world_simplify", GlyphStyle.Regular, tick);

        var simplified = generator.SimplifyGlyph(original, targetStrokeCount: original.StrokeCount - 3, createdTick: tick);

        Assert.True(simplified.StrokeCount < original.StrokeCount);
        Assert.Equal(original.Id, simplified.SimplifiedFrom);
        Assert.Equal(GlyphStyle.Simplified, simplified.Style);
    }

    [Fact]
    public void SimplifyGlyph_Adds_Historical_Variant_With_Original_Code()
    {
        var generator = new CjkScriptGenerator();
        var lexeme = CreateLexeme("lex_variant", SemanticField.Water);
        var tick = AbstractionsCanonicalTick.FromLong(0);

        var original = generator.GenerateGlyph(lexeme, "cjk_test", "world_variant", GlyphStyle.Regular, tick);

        var simplified = generator.SimplifyGlyph(original, targetStrokeCount: original.StrokeCount - 2, createdTick: tick);

        Assert.NotNull(simplified.Variants);
        Assert.Contains(simplified.Variants!, v =>
            v.GlyphCode == original.GlyphCode && v.VariantType == GlyphVariantType.Historical);
    }
}
