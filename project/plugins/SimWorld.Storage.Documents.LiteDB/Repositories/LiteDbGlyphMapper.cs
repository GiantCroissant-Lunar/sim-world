using System.Text.Json;
using SimWorld.Language.Abstractions.Models;

namespace SimWorld.Storage.Documents.LiteDB.Repositories;

internal static class LiteDbGlyphMapper
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    public static Glyph ToDomain(LiteDbGlyphDocument document)
    {
        if (document is null) throw new ArgumentNullException(nameof(document));

        if (string.IsNullOrWhiteSpace(document.PayloadJson))
        {
            throw new InvalidOperationException("Glyph document payload is missing.");
        }

        var glyph = JsonSerializer.Deserialize<Glyph>(document.PayloadJson, SerializerOptions);
        if (glyph is null)
        {
            throw new InvalidOperationException("Glyph document payload could not be deserialized.");
        }

        return glyph;
    }

    public static LiteDbGlyphDocument ToDocument(Glyph glyph)
    {
        if (glyph is null) throw new ArgumentNullException(nameof(glyph));

        var payload = JsonSerializer.Serialize(glyph, SerializerOptions);

        return new LiteDbGlyphDocument
        {
            Key = glyph.Id,
            Id = glyph.Id,
            LexemeId = glyph.LexemeId,
            ScriptId = glyph.ScriptId,
            PayloadJson = payload
        };
    }
}
