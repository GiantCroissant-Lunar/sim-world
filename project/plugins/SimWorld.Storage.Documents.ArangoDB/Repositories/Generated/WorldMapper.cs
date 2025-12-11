// RFC-023 Pilot: Static mapper for generated World repository
// This provides the mapping methods that the source-generated repository calls.

using SimWorld.Abstractions;

namespace SimWorld.Storage.ArangoDB.Repositories.Generated;

/// <summary>
/// Static mapper for World domain and ArangoWorldDocument conversion.
/// Used by the source-generated GeneratedWorldRepository.
/// </summary>
/// <remarks>
/// In the full implementation (post RFC-021), this would be a Mapperly-generated mapper.
/// For the pilot, we use static methods that mirror the existing repository mapping logic.
/// </remarks>
internal static class WorldMapper
{
    /// <summary>
    /// Maps an ArangoDB document to a World domain model.
    /// </summary>
    public static World ToDomain(ArangoWorldDocument document)
    {
        if (document is null)
            throw new System.ArgumentNullException(nameof(document));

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

    /// <summary>
    /// Maps a World domain model to an ArangoDB document.
    /// </summary>
    public static ArangoWorldDocument ToDocument(World world)
    {
        if (world is null)
            throw new System.ArgumentNullException(nameof(world));

        return new ArangoWorldDocument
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
