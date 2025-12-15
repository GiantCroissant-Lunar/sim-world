namespace SimWorld.Storage;

public sealed record DomainHead
{
    public required string DomainLayer { get; init; }

    public required string HeadHash { get; init; }

    public required long HeadTick { get; init; }
}
