namespace SimWorld.Storage.Documents.LiteDB.Repositories;

internal sealed class LiteDbOrthFormDocument
{
    public string Key { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;

    public string LexemeId { get; set; } = string.Empty;

    public string ScriptId { get; set; } = string.Empty;

    public string PayloadJson { get; set; } = string.Empty;
}
