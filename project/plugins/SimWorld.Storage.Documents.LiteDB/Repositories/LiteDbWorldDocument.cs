namespace SimWorld.Storage.Documents.LiteDB.Repositories;

internal sealed class LiteDbWorldDocument
{
    public string Key { get; set; } = string.Empty;
    public string Id { get; set; } = string.Empty;
    public int Seed { get; set; }
    public long CurrentTick { get; set; }
    public string CurrentPhase { get; set; } = string.Empty;
    public string GenesisHash { get; set; } = string.Empty;
    public string CurrentHash { get; set; } = string.Empty;
    public long CreatedAt { get; set; }
    public long UpdatedAt { get; set; }
}
