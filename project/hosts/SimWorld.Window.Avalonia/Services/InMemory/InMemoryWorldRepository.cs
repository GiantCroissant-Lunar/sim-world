using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;

namespace SimWorld.Window.Avalonia.Services.InMemory;

/// <summary>
/// In-memory implementation of <see cref="IWorldRepository"/> for development/testing.
/// </summary>
public sealed class InMemoryWorldRepository : IWorldRepository
{
    private readonly Dictionary<string, World> _worlds = new();
    private readonly object _lock = new();

    public Task<World> Create(World world, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            _worlds[world.Id] = world;
            return Task.FromResult(world);
        }
    }

    public Task<World?> GetById(string id, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult(_worlds.TryGetValue(id, out var world) ? world : null);
        }
    }

    public Task Update(World world, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            _worlds[world.Id] = world;
            return Task.CompletedTask;
        }
    }

    public Task<bool> Exists(string id, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult(_worlds.ContainsKey(id));
        }
    }

    /// <summary>
    /// Gets all worlds (for debugging/inspection).
    /// </summary>
    public IReadOnlyCollection<World> Worlds
    {
        get
        {
            lock (_lock)
            {
                return _worlds.Values.ToList().AsReadOnly();
            }
        }
    }

    /// <summary>
    /// Clears all worlds.
    /// </summary>
    public void Clear()
    {
        lock (_lock)
        {
            _worlds.Clear();
        }
    }
}
