using System.Text.Json;
using SimWorld.Language.Abstractions.Models;

namespace SimWorld.Storage.Documents.LiteDB.Repositories;

internal static class LiteDbLexemeMapper
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    public static Lexeme ToDomain(LiteDbLexemeDocument document)
    {
        if (document is null) throw new ArgumentNullException(nameof(document));

        if (string.IsNullOrWhiteSpace(document.PayloadJson))
        {
            throw new InvalidOperationException("Lexeme document payload is missing.");
        }

        var lexeme = JsonSerializer.Deserialize<Lexeme>(document.PayloadJson, SerializerOptions);
        if (lexeme is null)
        {
            throw new InvalidOperationException("Lexeme document payload could not be deserialized.");
        }

        return lexeme;
    }

    public static LiteDbLexemeDocument ToDocument(Lexeme lexeme)
    {
        if (lexeme is null) throw new ArgumentNullException(nameof(lexeme));

        var payload = JsonSerializer.Serialize(lexeme, SerializerOptions);

        return new LiteDbLexemeDocument
        {
            Key = lexeme.Id,
            Id = lexeme.Id,
            LanguageId = lexeme.LanguageId,
            PayloadJson = payload
        };
    }
}
