using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Core.Services;

/// <summary>
/// Default implementation of <see cref="ICjkScriptGenerator"/> that generates
/// deterministic PUA glyph codes and simple stroke count estimates based on
/// semantic field and phonological complexity.
/// </summary>
public sealed class CjkScriptGenerator : ICjkScriptGenerator
{
    /// <inheritdoc />
    public Glyph GenerateGlyph(Lexeme lexeme, string scriptId, string worldId, GlyphStyle style, CanonicalTick createdTick)
    {
        if (lexeme is null) throw new ArgumentNullException(nameof(lexeme));
        if (string.IsNullOrWhiteSpace(scriptId)) throw new ArgumentException("ScriptId cannot be null or empty.", nameof(scriptId));
        if (string.IsNullOrWhiteSpace(worldId)) throw new ArgumentException("WorldId cannot be null or empty.", nameof(worldId));

        var radical = GetRadicalForField(lexeme.SemanticField);
        var phonetic = GetPhoneticComponent(lexeme.AbstractPhonology);
        var glyphCode = GenerateStableGlyphCode(worldId, scriptId, lexeme.Id);
        var strokeCount = EstimateStrokeCount(style, lexeme.AbstractPhonology, radical, phonetic);
        var position = GetDefaultRadicalPosition(lexeme.SemanticField);

        var id = $"glyph_{scriptId}_{lexeme.Id}_{style}".ToLowerInvariant();

        return new Glyph
        {
            Id = id,
            LexemeId = lexeme.Id,
            ScriptId = scriptId,
            Radical = radical,
            PhoneticComponent = phonetic,
            Components = Array.Empty<string>(),
            GlyphCode = glyphCode,
            StrokeCount = strokeCount,
            Style = style,
            SimplifiedFrom = null,
            CreatedTick = createdTick,
            RadicalPosition = position,
            Variants = null
        };
    }

    /// <inheritdoc />
    public Glyph SimplifyGlyph(Glyph original, int targetStrokeCount, CanonicalTick createdTick)
    {
        if (original is null) throw new ArgumentNullException(nameof(original));

        if (targetStrokeCount <= 0)
        {
            targetStrokeCount = 1;
        }

        var simplifiedStrokeCount = Math.Max(1, Math.Min(targetStrokeCount, original.StrokeCount - 1));
        var simplifiedCode = GenerateStableSimplifiedCode(original);
        var id = $"{original.Id}_simplified";

        var variants = original.Variants is null
            ? new List<GlyphVariant>()
            : new List<GlyphVariant>(original.Variants);

        variants.Add(new GlyphVariant
        {
            GlyphCode = original.GlyphCode,
            VariantType = GlyphVariantType.Historical
        });

        return new Glyph
        {
            Id = id,
            LexemeId = original.LexemeId,
            ScriptId = original.ScriptId,
            Radical = original.Radical,
            PhoneticComponent = original.PhoneticComponent,
            Components = original.Components,
            GlyphCode = simplifiedCode,
            StrokeCount = simplifiedStrokeCount,
            Style = GlyphStyle.Simplified,
            SimplifiedFrom = original.Id,
            CreatedTick = createdTick,
            RadicalPosition = original.RadicalPosition,
            Variants = variants
        };
    }

    private static string GetRadicalForField(SemanticField field) => field switch
    {
        SemanticField.Water => "WATER",
        SemanticField.Earth or SemanticField.Space => "EARTH",
        SemanticField.Fire => "FIRE",
        SemanticField.Air => "AIR",
        SemanticField.Life or SemanticField.Animal or SemanticField.Plant => "LIFE",
        SemanticField.Death => "DEATH",
        SemanticField.Person or SemanticField.Body or SemanticField.Society or SemanticField.Religion => "PERSON",
        SemanticField.Food => "FOOD",
        SemanticField.Tool or SemanticField.Weapon or SemanticField.Building => "TOOL",
        SemanticField.Time => "TIME",
        SemanticField.Magic => "MAGIC",
        _ => "ABSTRACT"
    };

    private static RadicalPosition GetDefaultRadicalPosition(SemanticField field) => field switch
    {
        SemanticField.Water or SemanticField.Earth or SemanticField.Fire or SemanticField.Air => RadicalPosition.Left,
        SemanticField.Person or SemanticField.Animal or SemanticField.Plant or SemanticField.Life => RadicalPosition.Left,
        SemanticField.Building or SemanticField.Space => RadicalPosition.Bottom,
        _ => RadicalPosition.Left
    };

    private static string GetPhoneticComponent(string abstractPhonology)
    {
        if (string.IsNullOrWhiteSpace(abstractPhonology))
        {
            return string.Empty;
        }

        // Use first 3 characters of the abstract phonology, upper-cased,
        // as a simple phonetic indicator (e.g., LIN, KAL).
        var normalized = abstractPhonology.Trim();
        var length = Math.Min(3, normalized.Length);
        return normalized[..length].ToUpperInvariant();
    }

    private static int EstimateStrokeCount(GlyphStyle style, string abstractPhonology, string radical, string? phonetic)
    {
        var baseStrokes = style switch
        {
            GlyphStyle.Oracle => 16,
            GlyphStyle.Seal => 14,
            GlyphStyle.Clerical => 13,
            GlyphStyle.Regular => 12,
            GlyphStyle.Running => 10,
            GlyphStyle.Cursive => 8,
            GlyphStyle.Simplified => 6,
            _ => 12
        };

        var complexity = string.IsNullOrWhiteSpace(abstractPhonology)
            ? 0
            : Math.Min(abstractPhonology.Length, 8);

        var extra = complexity / 2;
        return baseStrokes + extra;
    }

    private static string GenerateStableGlyphCode(string worldId, string scriptId, string lexemeId)
    {
        var input = $"{worldId}:{scriptId}:{lexemeId}";
        var bytes = Encoding.UTF8.GetBytes(input);
        Span<byte> hash = stackalloc byte[32];
        SHA256.HashData(bytes, hash);

        // Map first 2 bytes into the Private Use Area U+E000-U+F8FF (size 0x1900).
        var index = BitConverter.ToUInt16(hash[..2]) % 0x1900;
        var codePoint = 0xE000 + index;
        return $"U+{codePoint:X4}";
    }

    private static string GenerateStableSimplifiedCode(Glyph original)
    {
        var input = $"{original.ScriptId}:{original.LexemeId}:{original.GlyphCode}:simplified";
        var bytes = Encoding.UTF8.GetBytes(input);
        Span<byte> hash = stackalloc byte[32];
        SHA256.HashData(bytes, hash);

        var index = BitConverter.ToUInt16(hash[..2]) % 0x1900;
        var codePoint = 0xE000 + index;
        return $"U+{codePoint:X4}";
    }
}
