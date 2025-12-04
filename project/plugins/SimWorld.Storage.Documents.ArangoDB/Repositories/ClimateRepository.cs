using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Climate;

namespace SimWorld.Storage.ArangoDB.Repositories;

public sealed class ClimateRepository : IClimateRepository
{
    private readonly ArangoDbContext _context;

    public ClimateRepository(ArangoDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public Task SaveClimateZone(ClimateZone climateZone, CancellationToken cancellationToken = default)
    {
        if (climateZone is null) throw new ArgumentNullException(nameof(climateZone));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var doc = new ArangoClimateZoneDocument
            {
                Key = climateZone.Id,
                Id = climateZone.Id,
                RegionId = climateZone.RegionId,
                Type = climateZone.Type,
                AvgTemp = climateZone.AvgTemp,
                AnnualRainfall = climateZone.AnnualRainfall,
                LastUpdated = climateZone.LastUpdated
            };

            if (db.Query<ArangoClimateZoneDocument>().Any(c => c.Key == climateZone.Id))
            {
                db.UpdateById<ArangoClimateZoneDocument>(climateZone.Id, doc);
            }
            else
            {
                db.Insert<ArangoClimateZoneDocument>(doc);
            }
        }, cancellationToken);
    }

    public Task<ClimateZone?> GetClimateZoneById(string id, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

        return Task.Run<ClimateZone?>(() =>
        {
            using var db = _context.CreateDatabase();
            var doc = db.Query<ArangoClimateZoneDocument>().FirstOrDefault(c => c.Key == id);

            if (doc is null) return null;

            return new ClimateZone
            {
                Id = doc.Id,
                RegionId = doc.RegionId,
                Type = doc.Type,
                AvgTemp = (float)doc.AvgTemp,
                AnnualRainfall = (float)doc.AnnualRainfall,
                LastUpdated = doc.LastUpdated
            };
        }, cancellationToken);
    }

    public Task<IEnumerable<ClimateZone>> GetClimateZonesByRegionId(string regionId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(regionId)) throw new ArgumentNullException(nameof(regionId));

        return Task.Run<IEnumerable<ClimateZone>>(() =>
        {
            using var db = _context.CreateDatabase();
            var docs = db.Query<ArangoClimateZoneDocument>().Where(c => c.RegionId == regionId).ToList();

            return docs.Select(doc => new ClimateZone
            {
                Id = doc.Id,
                RegionId = doc.RegionId,
                Type = doc.Type,
                AvgTemp = (float)doc.AvgTemp,
                AnnualRainfall = (float)doc.AnnualRainfall,
                LastUpdated = doc.LastUpdated
            });
        }, cancellationToken);
    }
}
