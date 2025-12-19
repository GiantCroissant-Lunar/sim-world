using System.Text.Json;

namespace SimWorld.Storage.Documents.LiteDB.Repositories;

internal static class LiteDbLanguageMapper
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    public static LanguageModel ToDomain(LiteDbLanguageDocument document)
    {
        if (document is null) throw new ArgumentNullException(nameof(document));

        if (string.IsNullOrWhiteSpace(document.PayloadJson))
        {
            throw new InvalidOperationException("Language document payload is missing.");
        }

        var language = JsonSerializer.Deserialize<LanguageModel>(document.PayloadJson, SerializerOptions);
        if (language is null)
        {
            throw new InvalidOperationException("Language document payload could not be deserialized.");
        }

        return language;
    }

    public static LiteDbLanguageDocument ToDocument(LanguageModel language)
    {
        if (language is null) throw new ArgumentNullException(nameof(language));

        var payload = JsonSerializer.Serialize(language, SerializerOptions);

        return new LiteDbLanguageDocument
        {
            Key = language.Id,
            Id = language.Id,
            Family = language.Family,
            PayloadJson = payload
        };
    }
}
