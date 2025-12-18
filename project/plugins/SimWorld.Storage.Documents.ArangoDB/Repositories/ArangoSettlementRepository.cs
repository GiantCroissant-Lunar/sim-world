using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using DomainSettlement = SimWorld.Settlement.Settlement;
using DomainISettlementRepository = SimWorld.Settlement.ISettlementRepository;

namespace SimWorld.Storage.ArangoDB.Repositories;

/// <summary>
/// ArangoDB implementation of <see cref="DomainISettlementRepository"/>.
/// </summary>
public sealed class ArangoSettlementRepository : DomainISettlementRepository
{
    private readonly ArangoDbContext _context;

    private const string CollectionName = "settlements";

    public ArangoSettlementRepository(ArangoDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    private static Collection<T> ToCollection<T>(IEnumerable<T>? values)
    {
        return values is null
            ? new Collection<T>()
            : new Collection<T>(values.ToList());
    }

    private static ArangoSettlementDocument ToDocument(DomainSettlement settlement)
    {
        if (settlement is null) throw new ArgumentNullException(nameof(settlement));

        return new ArangoSettlementDocument
        {
            Key = settlement.Id,
            Id = settlement.Id,
            Name = settlement.Name,
            Type = settlement.Type.ToString(),
            RegionId = settlement.RegionId,
            DominantCultureId = settlement.DominantCultureId,
            ControllingStateId = settlement.ControllingStateId,
            Population = settlement.Population,
            Latitude = settlement.Latitude,
            Longitude = settlement.Longitude,
            Elevation = settlement.Elevation,
            FoundedTick = settlement.FoundedTick,
            EndTick = settlement.EndTick,
            IsCapital = settlement.IsCapital,
            PopulationHistory = ToCollection(settlement.PopulationHistory?.Select(h => new ArangoPopulationHistoryEntry
            {
                Tick = h.Tick,
                Population = h.Population,
                Reason = h.Reason
            })),
            CarryingCapacity = settlement.CarryingCapacity,
            GrowthRate = settlement.GrowthRate,
            Prosperity = settlement.Prosperity,
            TradeRouteIds = ToCollection(settlement.TradeRouteIds),
            Notes = settlement.Notes
        };
    }

    private static DomainSettlement ToDomain(ArangoSettlementDocument document)
    {
        if (document is null) throw new ArgumentNullException(nameof(document));

        var type = Enum.TryParse<global::SimWorld.Settlement.SettlementType>(document.Type, out var parsedType)
            ? parsedType
            : global::SimWorld.Settlement.SettlementType.Village;

        return new DomainSettlement
        {
            Id = document.Id,
            Name = document.Name,
            Type = type,
            RegionId = document.RegionId,
            DominantCultureId = document.DominantCultureId,
            ControllingStateId = document.ControllingStateId,
            Population = document.Population,
            Latitude = document.Latitude,
            Longitude = document.Longitude,
            Elevation = document.Elevation,
            FoundedTick = document.FoundedTick,
            EndTick = document.EndTick,
            IsCapital = document.IsCapital,
            PopulationHistory = document.PopulationHistory?.Select(h => new global::SimWorld.Settlement.PopulationHistoryEntry
            {
                Tick = h.Tick,
                Population = h.Population,
                Reason = h.Reason
            }).ToList() ?? new List<global::SimWorld.Settlement.PopulationHistoryEntry>(),
            CarryingCapacity = document.CarryingCapacity,
            GrowthRate = document.GrowthRate,
            Prosperity = document.Prosperity,
            TradeRouteIds = document.TradeRouteIds?.ToArray() ?? Array.Empty<string>(),
            Notes = document.Notes
        };
    }

    /// <inheritdoc />
    public Task<DomainSettlement?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        if (id is null) throw new ArgumentNullException(nameof(id));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = db.Query<ArangoSettlementDocument>()
                .FirstOrDefault(s => s.Id == id);

            return document is null ? null : ToDomain(document);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<DomainSettlement>> GetByRegionAsync(string regionId, CancellationToken cancellationToken = default)
    {
        if (regionId is null) throw new ArgumentNullException(nameof(regionId));

        return Task.Run<IReadOnlyList<DomainSettlement>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoSettlementDocument>()
                .Where(s => s.RegionId == regionId)
                .ToList();

            return documents
                .Select(d => ToDomain(d))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<DomainSettlement>> GetByCultureAsync(string cultureId, CancellationToken cancellationToken = default)
    {
        if (cultureId is null) throw new ArgumentNullException(nameof(cultureId));

        return Task.Run<IReadOnlyList<DomainSettlement>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoSettlementDocument>()
                .Where(s => s.DominantCultureId == cultureId)
                .ToList();

            return documents
                .Select(d => ToDomain(d))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<DomainSettlement>> GetByStateAsync(string stateId, CancellationToken cancellationToken = default)
    {
        if (stateId is null) throw new ArgumentNullException(nameof(stateId));

        return Task.Run<IReadOnlyList<DomainSettlement>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoSettlementDocument>()
                .Where(s => s.ControllingStateId == stateId)
                .ToList();

            return documents
                .Select(d => ToDomain(d))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<DomainSettlement>> GetCapitalsAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run<IReadOnlyList<DomainSettlement>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoSettlementDocument>()
                .Where(s => s.IsCapital)
                .ToList();

            return documents
                .Select(d => ToDomain(d))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<DomainSettlement>> GetByMinPopulationAsync(long minPopulation, CancellationToken cancellationToken = default)
    {
        return Task.Run<IReadOnlyList<DomainSettlement>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoSettlementDocument>()
                .Where(s => s.Population >= minPopulation)
                .ToList();

            return documents
                .Select(d => ToDomain(d))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<DomainSettlement> CreateAsync(DomainSettlement settlement, CancellationToken cancellationToken = default)
    {
        if (settlement is null) throw new ArgumentNullException(nameof(settlement));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = ToDocument(settlement);
            db.Insert<ArangoSettlementDocument>(document);
            return settlement;
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task UpdateAsync(DomainSettlement settlement, CancellationToken cancellationToken = default)
    {
        if (settlement is null) throw new ArgumentNullException(nameof(settlement));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = ToDocument(settlement);
            db.UpdateById<ArangoSettlementDocument>(document.Key, document);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<DomainSettlement>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run<IReadOnlyList<DomainSettlement>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoSettlementDocument>().ToList();

            return documents
                .Select(d => ToDomain(d))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }
}
