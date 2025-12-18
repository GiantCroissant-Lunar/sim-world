namespace SimWorld.Abstractions.Ecs;

/// <summary>
/// Builds ECS world state from snapshot + events.
/// </summary>
/// <remarks>
/// Per RFC-012 §6.2, this interface supports rebuilding world state
/// from a snapshot plus event tail for efficient replay.
/// </remarks>
public interface IEcsStateBuilder
{
    /// <summary>
    /// Reconstructs a world's ECS state at a given tick.
    /// </summary>
    /// <param name="domainName">The domain name of the world to build.</param>
    /// <param name="snapshot">Optional snapshot to start from.</param>
    /// <param name="eventsSinceSnapshot">Events since the snapshot to replay.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The reconstructed simulation world.</returns>
    Task<ISimWorld> BuildWorldStateAsync(
        string domainName,
        EcsWorldSnapshot? snapshot,
        IAsyncEnumerable<WorldEvent> eventsSinceSnapshot,
        CancellationToken ct = default);
}

/// <summary>
/// Snapshot of an ECS world's state at a point in time.
/// </summary>
/// <param name="DomainName">The domain name of the world.</param>
/// <param name="Tick">The tick at which the snapshot was taken.</param>
/// <param name="GlobalTick">The global tick at snapshot time.</param>
/// <param name="SerializedData">Serialized ECS state data.</param>
/// <param name="EntityCount">Number of entities in the snapshot.</param>
/// <param name="Hash">Hash of the snapshot for verification.</param>
public record EcsWorldSnapshot(
    string DomainName,
    long Tick,
    long GlobalTick,
#pragma warning disable CA1819 // Properties should not return arrays
    byte[] SerializedData,
#pragma warning restore CA1819 // Properties should not return arrays
    int EntityCount,
    string Hash);
