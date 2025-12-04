using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Hydrology;

namespace SimWorld.Storage.ArangoDB.Repositories;

public sealed class HydrologyRepository : IHydrologyRepository
{
    private readonly ArangoDbContext _context;
    private const string RegionCollectionName = "geology_regions";

    public HydrologyRepository(ArangoDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public Task SaveRiverSegment(RiverSegment segment, CancellationToken cancellationToken = default)
    {
        if (segment is null) throw new ArgumentNullException(nameof(segment));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var doc = new ArangoRiverSegmentDocument
            {
                Key = segment.Id,
                Id = segment.Id,
                From = $"{RegionCollectionName}/{segment.SourceRegionId}",
                To = $"{RegionCollectionName}/{segment.TargetRegionId}",
                SegmentId = segment.Id,
                VoronoiEdgeId = segment.VoronoiEdgeId,
                Volume = segment.Volume,
                SedimentLoad = segment.SedimentLoad,
                RiverId = segment.RiverId
            };

            if (db.Query<ArangoRiverSegmentDocument>().Any(s => s.Key == segment.Id))
            {
                db.UpdateById<ArangoRiverSegmentDocument>(segment.Id, doc);
            }
            else
            {
                db.Insert<ArangoRiverSegmentDocument>(doc);
            }
        }, cancellationToken);
    }

    public Task<RiverSegment?> GetRiverSegmentById(string id, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

        return Task.Run<RiverSegment?>(() =>
        {
            using var db = _context.CreateDatabase();
            var doc = db.Query<ArangoRiverSegmentDocument>().FirstOrDefault(s => s.Key == id);

            if (doc is null) return null;

            // Parse From/To handles to get raw IDs if needed, but RiverSegment stores raw IDs
            // We assume the handles are formatted as "collection/id"
            var sourceId = doc.From.Split('/').Last();
            var targetId = doc.To.Split('/').Last();

            return new RiverSegment
            {
                Id = doc.SegmentId,
                SourceRegionId = sourceId,
                TargetRegionId = targetId,
                VoronoiEdgeId = doc.VoronoiEdgeId,
                Volume = (float)doc.Volume,
                SedimentLoad = (float)doc.SedimentLoad,
                RiverId = doc.RiverId
            };
        }, cancellationToken);
    }

    public Task<IEnumerable<RiverSegment>> GetRiverSegmentsByRiverId(string riverId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(riverId)) throw new ArgumentNullException(nameof(riverId));

        return Task.Run<IEnumerable<RiverSegment>>(() =>
        {
            using var db = _context.CreateDatabase();
            var docs = db.Query<ArangoRiverSegmentDocument>().Where(s => s.RiverId == riverId).ToList();

            return docs.Select(doc =>
            {
                var sourceId = doc.From.Split('/').Last();
                var targetId = doc.To.Split('/').Last();

                return new RiverSegment
                {
                    Id = doc.SegmentId,
                    SourceRegionId = sourceId,
                    TargetRegionId = targetId,
                    VoronoiEdgeId = doc.VoronoiEdgeId,
                    Volume = (float)doc.Volume,
                    SedimentLoad = (float)doc.SedimentLoad,
                    RiverId = doc.RiverId
                };
            });
        }, cancellationToken);
    }
}
