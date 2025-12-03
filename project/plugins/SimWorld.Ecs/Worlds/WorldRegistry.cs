using SimWorld.Abstractions.Ecs;

namespace SimWorld.Ecs.Worlds;

/// <summary>
/// Registry of all ECS worlds in the simulation.
/// </summary>
public sealed class WorldRegistry : IWorldRegistry, IDisposable
{
    private readonly Dictionary<string, ISimWorld> _worldsByName;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="WorldRegistry"/> class.
    /// </summary>
    /// <param name="physical">The physical world.</param>
    /// <param name="eco">The ecological world.</param>
    /// <param name="socioCultural">The socio-cultural world.</param>
    public WorldRegistry(
        IPhysicalWorld physical,
        IEcoWorld eco,
        ISocioCulturalWorld socioCultural)
    {
        Physical = physical ?? throw new ArgumentNullException(nameof(physical));
        Eco = eco ?? throw new ArgumentNullException(nameof(eco));
        SocioCultural = socioCultural ?? throw new ArgumentNullException(nameof(socioCultural));

        _worldsByName = new Dictionary<string, ISimWorld>(StringComparer.OrdinalIgnoreCase)
        {
            [physical.DomainName] = physical,
            [eco.DomainName] = eco,
            [socioCultural.DomainName] = socioCultural
        };
    }

    /// <inheritdoc />
    public IPhysicalWorld Physical { get; }

    /// <inheritdoc />
    public IEcoWorld Eco { get; }

    /// <inheritdoc />
    public ISocioCulturalWorld SocioCultural { get; }

    /// <inheritdoc />
    public IEnumerable<ISimWorld> AllWorlds
    {
        get
        {
            yield return Physical;
            yield return Eco;
            yield return SocioCultural;
        }
    }

    /// <inheritdoc />
    public ISimWorld? GetWorld(string domainName)
    {
        return _worldsByName.TryGetValue(domainName, out var world) ? world : null;
    }

    /// <summary>
    /// Disposes all worlds in the registry.
    /// </summary>
    public void Dispose()
    {
        if (_disposed) return;

        Physical.Dispose();
        Eco.Dispose();
        SocioCultural.Dispose();

        _disposed = true;
    }
}
