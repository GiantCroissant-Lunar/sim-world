namespace SimWorld.Storage.Documents.LiteDB.Repositories;

internal sealed class LiteDbLexemeDocument
{
    public string Key { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;

    public string LanguageId { get; set; } = string.Empty;

    public string PayloadJson { get; set; } = string.Empty;
}
