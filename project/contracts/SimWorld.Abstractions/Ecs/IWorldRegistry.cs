namespace SimWorld.Abstractions.Ecs;

/// <summary>
/// Registry of all ECS worlds in the simulation.
/// Provides access to domain-specific worlds and iteration over all worlds.
/// </summary>
/// <remarks>
/// Per RFC-012 §3.2, worlds are registered in DI as singletons.
/// This registry is a thin adapter over DI-resolved worlds.
/// Tests can inject stub/mock worlds via the same interface.
/// </remarks>
public interface IWorldRegistry
{
    /// <summary>
    /// Gets the physical simulation world.
    /// </summary>
    IPhysicalWorld Physical { get; }

    /// <summary>
    /// Gets the ecological simulation world.
    /// </summary>
    IEcoWorld Eco { get; }

    /// <summary>
    /// Gets the socio-cultural simulation world.
    /// </summary>
    ISocioCulturalWorld SocioCultural { get; }

    /// <summary>
    /// Gets all worlds for iteration.
    /// </summary>
    IEnumerable<ISimWorld> AllWorlds { get; }

    /// <summary>
    /// Gets a world by its domain name.
    /// </summary>
    /// <param name="domainName">The domain name to look up.</param>
    /// <returns>The world, or null if not found.</returns>
    ISimWorld? GetWorld(string domainName);
}
