using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Abstractions;
using SimWorld.Geology.Abstractions;

using GeologyPlate = SimWorld.Geology.Abstractions.Plate;

namespace SimWorld.Storage.ArangoDB.Repositories;

public sealed class GeologyRepository : IGeologyRepository
{
    private readonly ArangoDbContext _context;

    public GeologyRepository(ArangoDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public Task SavePlate(GeologyPlate plate, CancellationToken cancellationToken = default)
    {
        if (plate is null) throw new ArgumentNullException(nameof(plate));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var doc = new ArangoPlateDocument
            {
                Key = plate.Id,
                Id = plate.Id,
                WorldId = plate.WorldId,
                Center = plate.Center,
                Velocity = plate.Velocity,
                Density = plate.Density,
                ElevationBase = plate.ElevationBase,
                FormedTick = plate.FormedTick,
                BoundaryIds = plate.BoundaryIds
            };

            // Upsert: replace if exists, insert if not
            if (db.Query<ArangoPlateDocument>().Any(p => p.Key == plate.Id))
            {
                db.UpdateById<ArangoPlateDocument>(plate.Id, doc);
            }
            else
            {
                db.Insert<ArangoPlateDocument>(doc);
            }
        }, cancellationToken);
    }

    public Task<GeologyPlate?> GetPlateById(string id, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

        return Task.Run<GeologyPlate?>(() =>
        {
            using var db = _context.CreateDatabase();
            var doc = db.Query<ArangoPlateDocument>().FirstOrDefault(p => p.Key == id);

            if (doc is null) return null;

            return new GeologyPlate
            {
                Id = doc.Id,
                WorldId = doc.WorldId,
                Center = doc.Center,
                Velocity = doc.Velocity,
                Density = (float)doc.Density,
                ElevationBase = doc.ElevationBase,
                FormedTick = doc.FormedTick,
                BoundaryIds = doc.BoundaryIds
            };
        }, cancellationToken);
    }

    public Task<IEnumerable<GeologyPlate>> GetPlatesByWorldId(string worldId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(worldId)) throw new ArgumentNullException(nameof(worldId));

        return Task.Run<IEnumerable<GeologyPlate>>(() =>
        {
            using var db = _context.CreateDatabase();
            var docs = db.Query<ArangoPlateDocument>().Where(p => p.WorldId == worldId).ToList();

            return docs.Select(doc => new GeologyPlate
            {
                Id = doc.Id,
                WorldId = doc.WorldId,
                Center = doc.Center,
                Velocity = doc.Velocity,
                Density = (float)doc.Density,
                ElevationBase = doc.ElevationBase,
                FormedTick = doc.FormedTick,
                BoundaryIds = doc.BoundaryIds
            });
        }, cancellationToken);
    }

    public Task SaveRegionData(GeologyRegionData regionData, CancellationToken cancellationToken = default)
    {
        if (regionData is null) throw new ArgumentNullException(nameof(regionData));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var doc = new ArangoGeologyRegionDocument
            {
                Key = regionData.RegionId,
                RegionId = regionData.RegionId,
                VoronoiCellIds = regionData.VoronoiCellIds,
                VersionTick = regionData.VersionTick,
                TerrainSourceOverride = regionData.TerrainSourceOverride
            };

            if (db.Query<ArangoGeologyRegionDocument>().Any(r => r.Key == regionData.RegionId))
            {
                db.UpdateById<ArangoGeologyRegionDocument>(regionData.RegionId, doc);
            }
            else
            {
                db.Insert<ArangoGeologyRegionDocument>(doc);
            }
        }, cancellationToken);
    }

    public Task<GeologyRegionData?> GetRegionData(string regionId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(regionId)) throw new ArgumentNullException(nameof(regionId));

        return Task.Run<GeologyRegionData?>(() =>
        {
            using var db = _context.CreateDatabase();
            var doc = db.Query<ArangoGeologyRegionDocument>().FirstOrDefault(r => r.Key == regionId);

            if (doc is null) return null;

            return new GeologyRegionData
            {
                RegionId = doc.RegionId,
                VoronoiCellIds = doc.VoronoiCellIds,
                VersionTick = doc.VersionTick,
                TerrainSourceOverride = doc.TerrainSourceOverride
            };
        }, cancellationToken);
    }
}
