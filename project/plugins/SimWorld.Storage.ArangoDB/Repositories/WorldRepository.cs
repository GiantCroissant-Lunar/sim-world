using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Abstractions;

namespace SimWorld.Storage.ArangoDB.Repositories;

/// <summary>
/// ArangoDB-backed implementation of <see cref="IWorldRepository"/> that
/// persists <see cref="World"/> documents in the <c>worlds</c> collection
/// using <see cref="ArangoWorldDocument"/> as the stored representation.
/// </summary>
public sealed class WorldRepository : IWorldRepository
{
    private readonly ArangoDbContext _context;

    /// <summary>
    /// Initializes a new instance of the <see cref="WorldRepository"/> class.
    /// </summary>
    /// <param name="context">The ArangoDB context providing database connections.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is <c>null</c>.</exception>
    public WorldRepository(ArangoDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    private static ArangoWorldDocument ToDocument(World world)
    {
        if (world is null)
        {
            throw new ArgumentNullException(nameof(world));
        }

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

    private static World ToDomain(ArangoWorldDocument document)
    {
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

    /// <inheritdoc />
    public Task<World> Create(World world, CancellationToken cancellationToken = default)
    {
        if (world is null)
        {
            throw new ArgumentNullException(nameof(world));
        }

        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();
            var document = ToDocument(world);
            db.Insert<ArangoWorldDocument>(document);

            return world;
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<World?> GetById(string id, CancellationToken cancellationToken = default)
    {
        if (id is null)
        {
            throw new ArgumentNullException(nameof(id));
        }

        return Task.Run<World?>(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();

            var document = db.Query<ArangoWorldDocument>()
                .FirstOrDefault(w => w.Id == id);

            return document is null ? null : ToDomain(document);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task Update(World world, CancellationToken cancellationToken = default)
    {
        if (world is null)
        {
            throw new ArgumentNullException(nameof(world));
        }

        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();
            var document = ToDocument(world);
            db.UpdateById<ArangoWorldDocument>(document.Key, document);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> Exists(string id, CancellationToken cancellationToken = default)
    {
        if (id is null)
        {
            throw new ArgumentNullException(nameof(id));
        }

        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();
            var query = db.Query<ArangoWorldDocument>()
                .Where(w => w.Id == id)
                .Take(1);

            // Materialize a single document (if any) instead of relying on
            // provider-specific translation of Any() to a scalar boolean.
            var documents = query.ToList();
            return documents.Count > 0;
        }, cancellationToken);
    }
}
