using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Arch.Core;
using SimWorld.Abstractions.Ecs;
using ArchWorld = Arch.Core.World;

namespace SimWorld.Ecs.Worlds;

/// <summary>
/// Base implementation for simulation worlds in the multi-world ECS architecture.
/// </summary>
public abstract class SimWorldBase : ISimWorld
{
    private readonly ArchWorld _ecsWorld;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="SimWorldBase"/> class.
    /// </summary>
    /// <param name="domainName">The domain name for this world.</param>
    protected SimWorldBase(string domainName)
    {
        DomainName = domainName ?? throw new ArgumentNullException(nameof(domainName));
        _ecsWorld = ArchWorld.Create();
    }

    /// <inheritdoc />
    public string DomainName { get; }

    /// <inheritdoc />
    public long CurrentTick { get; protected set; }

    /// <inheritdoc />
    public bool IsEnabled { get; private set; } = true;

    /// <summary>
    /// Gets the underlying Arch ECS world.
    /// </summary>
    public ArchWorld EcsWorld => _ecsWorld;

    /// <inheritdoc />
    public void SetEnabled(bool enabled)
    {
        IsEnabled = enabled;
    }

    /// <inheritdoc />
    public abstract Task<IReadOnlyList<SimWorld.Abstractions.WorldEvent>> StepAsync(CancellationToken ct = default);

    /// <inheritdoc />
    public virtual void Reset()
    {
        CurrentTick = 0;
        // Clear all entities but keep the world
        _ecsWorld.Clear();
    }

    /// <summary>
    /// Creates an entity in this world.
    /// </summary>
    /// <typeparam name="T1">First component type.</typeparam>
    /// <param name="c1">First component value.</param>
    /// <returns>The created entity.</returns>
    protected Entity CreateEntity<T1>(T1 c1) where T1 : struct
    {
        ThrowIfDisposed();
        return _ecsWorld.Create(c1);
    }

    /// <summary>
    /// Creates an entity in this world with two components.
    /// </summary>
    protected Entity CreateEntity<T1, T2>(T1 c1, T2 c2)
        where T1 : struct
        where T2 : struct
    {
        ThrowIfDisposed();
        return _ecsWorld.Create(c1, c2);
    }

    /// <summary>
    /// Creates an entity in this world with three components.
    /// </summary>
    protected Entity CreateEntity<T1, T2, T3>(T1 c1, T2 c2, T3 c3)
        where T1 : struct
        where T2 : struct
        where T3 : struct
    {
        ThrowIfDisposed();
        return _ecsWorld.Create(c1, c2, c3);
    }

    /// <summary>
    /// Queries entities with specific components.
    /// </summary>
    protected void Query<T1, T2>(QueryDescription query, Action<Entity, T1, T2> action)
        where T1 : struct
        where T2 : struct
    {
        ThrowIfDisposed();
        _ecsWorld.Query(in query, (Entity entity, ref T1 c1, ref T2 c2) => action(entity, c1, c2));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Disposes managed resources.
    /// </summary>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;

        if (disposing)
        {
            _ecsWorld.Dispose();
        }

        _disposed = true;
    }

    /// <summary>
    /// Throws if this world has been disposed.
    /// </summary>
    protected void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(GetType().Name);
        }
    }
}
