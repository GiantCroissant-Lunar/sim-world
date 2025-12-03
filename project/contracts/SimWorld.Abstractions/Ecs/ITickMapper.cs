namespace SimWorld.Abstractions.Ecs;

/// <summary>
/// Maps between world-local ticks and global canonical ticks.
/// Each world has its own time scale, mapped to a global canonical tick.
/// </summary>
/// <remarks>
/// Per RFC-012 §3.3:
/// - WorldTick: Per-world (local) tick used for internal ECS stepping
/// - GlobalTick: Simulation-wide (canonical) tick used in WorldEvent.Tick and RFC-004 calendar mapping
///
/// Example mapping:
/// Global Tick 1000:
/// - Physical.WorldTick = 10000 (10x ratio)
/// - Eco.WorldTick = 1000 (1x ratio)
/// - SocioCultural.WorldTick = 100 (0.1x ratio)
/// </remarks>
public interface ITickMapper
{
    /// <summary>
    /// Converts a world-local tick to a global canonical tick.
    /// </summary>
    /// <param name="domainName">The domain name of the world.</param>
    /// <param name="worldTick">The world-local tick.</param>
    /// <returns>The global canonical tick.</returns>
    long ToGlobalTick(string domainName, long worldTick);

    /// <summary>
    /// Converts a global canonical tick to a world-local tick.
    /// </summary>
    /// <param name="domainName">The domain name of the world.</param>
    /// <param name="globalTick">The global canonical tick.</param>
    /// <returns>The world-local tick.</returns>
    long ToWorldTick(string domainName, long globalTick);

    /// <summary>
    /// Gets the tick ratio for a world (world ticks per global tick).
    /// </summary>
    /// <param name="domainName">The domain name of the world.</param>
    /// <returns>The tick ratio.</returns>
    double GetTickRatio(string domainName);

    /// <summary>
    /// Sets the tick ratio for a world.
    /// </summary>
    /// <param name="domainName">The domain name of the world.</param>
    /// <param name="ratio">The tick ratio (world ticks per global tick).</param>
    void SetTickRatio(string domainName, double ratio);
}
