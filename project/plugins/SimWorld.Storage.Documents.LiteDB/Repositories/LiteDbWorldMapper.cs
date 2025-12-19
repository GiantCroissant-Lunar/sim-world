using SimWorld.Abstractions;

namespace SimWorld.Storage.Documents.LiteDB.Repositories;

internal static class LiteDbWorldMapper
{
    public static World ToDomain(LiteDbWorldDocument document)
    {
        if (document is null) throw new ArgumentNullException(nameof(document));

        return new World
        {
            Id = document.Id,
            Seed = document.Seed,
            CurrentTick = document.CurrentTick,
            CurrentPhase = document.CurrentPhase,
            GenesisHash = document.GenesisHash,
            CurrentHash = document.CurrentHash,
            CreatedAt = document.CreatedAt,
            UpdatedAt = document.UpdatedAt
        };
    }

    public static LiteDbWorldDocument ToDocument(World world)
    {
        if (world is null) throw new ArgumentNullException(nameof(world));

        return new LiteDbWorldDocument
        {
            Key = world.Id,
            Id = world.Id,
            Seed = world.Seed,
            CurrentTick = world.CurrentTick,
            CurrentPhase = world.CurrentPhase,
            GenesisHash = world.GenesisHash,
            CurrentHash = world.CurrentHash,
            CreatedAt = world.CreatedAt,
            UpdatedAt = world.UpdatedAt
        };
    }
}
