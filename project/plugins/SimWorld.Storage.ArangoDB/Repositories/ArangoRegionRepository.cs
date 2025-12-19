using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Spatial.Abstractions;
using Plate.TimeDete.Time.Primitives;

namespace SimWorld.Storage.ArangoDB.Repositories;

/// <summary>
/// ArangoDB-backed implementation of <see cref="IRegionRepository"/> that
/// persists <see cref="Region"/> documents in the <c>regions</c> collection
/// using <see cref="ArangoRegionDocument"/> as the stored representation.
/// </summary>
public sealed class ArangoRegionRepository : IRegionRepository
{
    private readonly ArangoDbContext _context;

    /// <summary>
    /// Initializes a new instance of the <see cref="ArangoRegionRepository"/> class.
    /// </summary>
    /// <param name="context">The ArangoDB context providing database connections.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is <c>null</c>.</exception>
    public ArangoRegionRepository(ArangoDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    private static ArangoRegionDocument ToDocument(Region region)
    {
        return new ArangoRegionDocument
        {
            Key = region.Id.Value,
            Id = region.Id.Value,
            WorldId = region.WorldId,
            Level = region.Level,
            ParentId = region.ParentId?.Value,
            ChildIds = region.ChildIds.Select(c => c.Value).ToList(),
            NeighborIds = region.NeighborIds.Select(n => n.Value).ToList(),
            Site = region.Site,
            Vertices = region.Vertices.ToList(),
            Area = region.Area.Value,
            VoronoiCellIds = region.VoronoiCellIds?.ToList(),
            FormedTick = region.FormedTick.Value,
            DissolvedTick = region.DissolvedTick?.Value,
            Status = region.Status.ToString(),
            Type = region.Type.ToString(),
            Biome = region.Biome,
            SchemaVersion = region.SchemaVersion
        };
    }

    private static Region ToDomain(ArangoRegionDocument document)
    {
        return new Region
        {
            Id = new RegionId(document.Id),
            WorldId = document.WorldId,
            Level = document.Level,
            ParentId = document.ParentId is not null ? new RegionId(document.ParentId) : null,
            ChildIds = document.ChildIds.Select(c => new RegionId(c)).ToList(),
            NeighborIds = document.NeighborIds.Select(n => new RegionId(n)).ToList(),
            Site = document.Site,
            Vertices = document.Vertices,
            Area = new CanonicalArea(document.Area),
            VoronoiCellIds = document.VoronoiCellIds,
            FormedTick = new CanonicalTick(document.FormedTick),
            DissolvedTick = document.DissolvedTick.HasValue
                ? new CanonicalTick(document.DissolvedTick.Value)
                : null,
            Status = Enum.TryParse<RegionStatus>(document.Status, out var status)
                ? status
                : RegionStatus.Active,
            Type = Enum.TryParse<RegionType>(document.Type, out var type)
                ? type
                : RegionType.VoronoiCell,
            Biome = document.Biome,
            SchemaVersion = document.SchemaVersion
        };
    }

    /// <inheritdoc />
    public Task<Region?> GetByIdAsync(string regionId, CancellationToken cancellationToken = default)
    {
        if (regionId is null)
        {
            throw new ArgumentNullException(nameof(regionId));
        }

        return Task.Run<Region?>(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();

            var document = db.Query<ArangoRegionDocument>()
                .FirstOrDefault(r => r.Id == regionId);

            return document is null ? null : ToDomain(document);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<List<Region>> GetByWorldIdAsync(string worldId, CancellationToken cancellationToken = default)
    {
        if (worldId is null)
        {
            throw new ArgumentNullException(nameof(worldId));
        }

        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();

            var documents = db.Query<ArangoRegionDocument>()
                .Where(r => r.WorldId == worldId)
                .ToList();

            return documents.Select(ToDomain).ToList();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<List<Region>> GetByTypeAsync(RegionType regionType, CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();

            var typeString = regionType.ToString();
            var documents = db.Query<ArangoRegionDocument>()
                .Where(r => r.Type == typeString)
                .ToList();

            return documents.Select(ToDomain).ToList();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<List<Region>> GetChildrenAsync(string parentRegionId, CancellationToken cancellationToken = default)
    {
        if (parentRegionId is null)
        {
            throw new ArgumentNullException(nameof(parentRegionId));
        }

        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();

            var documents = db.Query<ArangoRegionDocument>()
                .Where(r => r.ParentId == parentRegionId)
                .ToList();

            return documents.Select(ToDomain).ToList();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task SaveAsync(Region region, CancellationToken cancellationToken = default)
    {
        if (region is null)
        {
            throw new ArgumentNullException(nameof(region));
        }

        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();
            var document = ToDocument(region);

            // Try update first, if it fails (not found), insert
            try
            {
                db.UpdateById<ArangoRegionDocument>(document.Key, document);
            }
            catch
            {
                db.Insert<ArangoRegionDocument>(document);
            }
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task DeleteAsync(string regionId, CancellationToken cancellationToken = default)
    {
        if (regionId is null)
        {
            throw new ArgumentNullException(nameof(regionId));
        }

        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();
            db.RemoveById<ArangoRegionDocument>(regionId);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<List<Region>> GetByLevelAsync(int level, CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();

            var documents = db.Query<ArangoRegionDocument>()
                .Where(r => r.Level == level)
                .ToList();

            return documents.Select(ToDomain).ToList();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<List<Region>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var db = _context.CreateDatabase();

            var documents = db.Query<ArangoRegionDocument>()
                .ToList();

            return documents.Select(ToDomain).ToList();
        }, cancellationToken);
    }
}
