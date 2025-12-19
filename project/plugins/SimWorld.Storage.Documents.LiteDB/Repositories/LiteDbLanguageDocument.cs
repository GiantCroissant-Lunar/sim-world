namespace SimWorld.Storage.Documents.LiteDB.Repositories;

internal sealed class LiteDbLanguageDocument
{
    public string Key { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;

    public string Family { get; set; } = string.Empty;

    public string PayloadJson { get; set; } = string.Empty;
}
