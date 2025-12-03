using System;
using Arch.Core;
using Arch.Core.Extensions;

namespace SimWorld.Ecs;

/// <summary>
/// Wraps an Arch ECS <see cref="World"/> instance and provides helper methods
/// for creating entities and running queries in the Sim-World simulation.
/// </summary>
public sealed class SimulationWorld : IDisposable
{
    private readonly World _world;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="SimulationWorld"/> class.
    /// </summary>
    /// <param name="world">The underlying Arch ECS world to wrap.</param>
    private SimulationWorld(World world)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
    }

    /// <summary>
    /// Creates a new <see cref="SimulationWorld"/> backed by a fresh
    /// <see cref="World"/> instance.
    /// </summary>
    /// <returns>The created <see cref="SimulationWorld"/>.</returns>
    public static SimulationWorld Create()
    {
        return new SimulationWorld(World.Create());
    }

    /// <summary>
    /// Creates a new entity with a single component in the underlying world.
    /// </summary>
    /// <typeparam name="T1">The type of the first component.</typeparam>
    /// <param name="component1">The component value to attach to the entity.</param>
    /// <returns>The created <see cref="Entity"/>.</returns>
    public Entity CreateEntity<T1>(T1 component1)
        where T1 : struct
    {
        ThrowIfDisposed();
        return _world.Create(component1);
    }

    /// <summary>
    /// Creates a new entity with two components in the underlying world.
    /// </summary>
    /// <typeparam name="T1">The type of the first component.</typeparam>
    /// <typeparam name="T2">The type of the second component.</typeparam>
    /// <param name="component1">The first component value.</param>
    /// <param name="component2">The second component value.</param>
    /// <returns>The created <see cref="Entity"/>.</returns>
    public Entity CreateEntity<T1, T2>(T1 component1, T2 component2)
        where T1 : struct
        where T2 : struct
    {
        ThrowIfDisposed();
        return _world.Create(component1, component2);
    }

    /// <summary>
    /// Creates a query description that matches entities containing both
    /// of the specified component types.
    /// </summary>
    /// <typeparam name="T1">The first required component type.</typeparam>
    /// <typeparam name="T2">The second required component type.</typeparam>
    /// <returns>A <see cref="QueryDescription"/> configured to match the components.</returns>
    public QueryDescription CreateQuery<T1, T2>()
        where T1 : struct
        where T2 : struct
    {
        ThrowIfDisposed();
        return new QueryDescription().WithAll<T1, T2>();
    }

    /// <summary>
    /// Represents an action that is invoked for each entity and its components
    /// when executing a query.
    /// </summary>
    /// <typeparam name="T1">The type of the first component.</typeparam>
    /// <typeparam name="T2">The type of the second component.</typeparam>
    /// <param name="entity">The matched entity.</param>
    /// <param name="component1">Reference to the first component.</param>
    /// <param name="component2">Reference to the second component.</param>
    public delegate void EntityComponentAction<T1, T2>(Entity entity, ref T1 component1, ref T2 component2)
        where T1 : struct
        where T2 : struct;

    /// <summary>
    /// Executes the specified query and invokes the provided action for each
    /// matching entity and its components.
    /// </summary>
    /// <typeparam name="T1">The type of the first component.</typeparam>
    /// <typeparam name="T2">The type of the second component.</typeparam>
    /// <param name="query">The query description to execute.</param>
    /// <param name="action">The callback to invoke for each matching entity.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="action"/> is <c>null</c>.</exception>
    /// <exception cref="ObjectDisposedException">Thrown when this instance has been disposed.</exception>
    public void Query<T1, T2>(in QueryDescription query, EntityComponentAction<T1, T2> action)
        where T1 : struct
        where T2 : struct
    {
        if (action is null)
        {
            throw new ArgumentNullException(nameof(action));
        }

        ThrowIfDisposed();

        _world.Query(in query, (Entity entity, ref T1 c1, ref T2 c2) => action(entity, ref c1, ref c2));
    }

    /// <summary>
    /// Releases the underlying <see cref="World"/> resources.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _world.Dispose();
        _disposed = true;
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(SimulationWorld));
        }
    }
}
