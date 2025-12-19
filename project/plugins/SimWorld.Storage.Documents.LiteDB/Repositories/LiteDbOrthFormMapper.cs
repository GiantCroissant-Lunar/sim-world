using System.Text.Json;
using SimWorld.Language.Abstractions.Models;

namespace SimWorld.Storage.Documents.LiteDB.Repositories;

internal static class LiteDbOrthFormMapper
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    public static OrthForm ToDomain(LiteDbOrthFormDocument document)
    {
        if (document is null) throw new ArgumentNullException(nameof(document));

        if (string.IsNullOrWhiteSpace(document.PayloadJson))
        {
            throw new InvalidOperationException("OrthForm document payload is missing.");
        }

        var orthForm = JsonSerializer.Deserialize<OrthForm>(document.PayloadJson, SerializerOptions);
        if (orthForm is null)
        {
            throw new InvalidOperationException("OrthForm document payload could not be deserialized.");
        }

        return orthForm;
    }

    public static LiteDbOrthFormDocument ToDocument(OrthForm orthForm)
    {
        if (orthForm is null) throw new ArgumentNullException(nameof(orthForm));

        var payload = JsonSerializer.Serialize(orthForm, SerializerOptions);

        return new LiteDbOrthFormDocument
        {
            Key = orthForm.Id,
            Id = orthForm.Id,
            LexemeId = orthForm.LexemeId,
            ScriptId = orthForm.ScriptId,
            PayloadJson = payload
        };
    }
}
