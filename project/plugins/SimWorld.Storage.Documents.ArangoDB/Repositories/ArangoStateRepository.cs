using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Political;

namespace SimWorld.Storage.ArangoDB.Repositories;

/// <summary>
/// ArangoDB implementation of <see cref="IStateRepository"/>.
/// </summary>
public sealed class ArangoStateRepository : IStateRepository
{
    private readonly ArangoDbContext _context;

    private const string CollectionName = "states";

    public ArangoStateRepository(ArangoDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    private static Collection<string> ToCollection(IEnumerable<string>? values)
    {
        return values is null
            ? new Collection<string>()
            : new Collection<string>(values.ToList());
    }

    private static ArangoStateDocument ToDocument(State state)
    {
        if (state is null) throw new ArgumentNullException(nameof(state));

        return new ArangoStateDocument
        {
            Key = state.Id,
            Id = state.Id,
            Name = state.Name,
            GovernmentType = state.GovernmentType.ToString(),
            SuccessionType = state.SuccessionType.ToString(),
            MilitaryDoctrine = state.MilitaryDoctrine.ToString(),
            DominantCultureId = state.DominantCultureId,
            CapitalId = state.CapitalId,
            ControlledRegionIds = ToCollection(state.ControlledRegionIds),
            AlliedStateIds = ToCollection(state.AlliedStateIds),
            AtWarWithStateIds = ToCollection(state.AtWarWithStateIds),
            VassalStateIds = ToCollection(state.VassalStateIds),
            SuzerainStateId = state.SuzerainStateId,
            Stability = state.Stability,
            Legitimacy = state.Legitimacy,
            FoundedTick = state.FoundedTick,
            EndTick = state.EndTick,
            CurrentRulerId = state.CurrentRulerId,
            DynastyId = state.DynastyId,
            Notes = state.Notes
        };
    }

    private static State ToDomain(ArangoStateDocument document)
    {
        if (document is null) throw new ArgumentNullException(nameof(document));

        var governmentType = Enum.TryParse<GovernmentType>(document.GovernmentType, out var parsedGovType)
            ? parsedGovType
            : GovernmentType.Tribal;

        var successionType = Enum.TryParse<SuccessionType>(document.SuccessionType, out var parsedSuccessionType)
            ? parsedSuccessionType
            : SuccessionType.Hereditary;

        var militaryDoctrine = Enum.TryParse<MilitaryDoctrine>(document.MilitaryDoctrine, out var parsedDoctrine)
            ? parsedDoctrine
            : MilitaryDoctrine.Defensive;

        return new State
        {
            Id = document.Id,
            Name = document.Name,
            GovernmentType = governmentType,
            SuccessionType = successionType,
            MilitaryDoctrine = militaryDoctrine,
            DominantCultureId = document.DominantCultureId,
            CapitalId = document.CapitalId,
            ControlledRegionIds = document.ControlledRegionIds?.ToArray() ?? Array.Empty<string>(),
            AlliedStateIds = document.AlliedStateIds?.ToArray() ?? Array.Empty<string>(),
            AtWarWithStateIds = document.AtWarWithStateIds?.ToArray() ?? Array.Empty<string>(),
            VassalStateIds = document.VassalStateIds?.ToArray() ?? Array.Empty<string>(),
            SuzerainStateId = document.SuzerainStateId,
            Stability = document.Stability,
            Legitimacy = document.Legitimacy,
            FoundedTick = document.FoundedTick,
            EndTick = document.EndTick,
            CurrentRulerId = document.CurrentRulerId,
            DynastyId = document.DynastyId,
            Notes = document.Notes
        };
    }

    /// <inheritdoc />
    public Task<State?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        if (id is null) throw new ArgumentNullException(nameof(id));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = db.Query<ArangoStateDocument>()
                .FirstOrDefault(s => s.Id == id);

            return document is null ? null : ToDomain(document);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<State>> GetByCultureAsync(string cultureId, CancellationToken cancellationToken = default)
    {
        if (cultureId is null) throw new ArgumentNullException(nameof(cultureId));

        return Task.Run<IReadOnlyList<State>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoStateDocument>()
                .Where(s => s.DominantCultureId == cultureId)
                .ToList();

            return documents
                .Select(d => ToDomain(d))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<State>> GetByRegionAsync(string regionId, CancellationToken cancellationToken = default)
    {
        if (regionId is null) throw new ArgumentNullException(nameof(regionId));

        return Task.Run<IReadOnlyList<State>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoStateDocument>()
                .Where(s => s.ControlledRegionIds.Contains(regionId))
                .ToList();

            return documents
                .Select(d => ToDomain(d))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<State>> GetAlliesAsync(string stateId, CancellationToken cancellationToken = default)
    {
        if (stateId is null) throw new ArgumentNullException(nameof(stateId));

        return Task.Run<IReadOnlyList<State>>(() =>
        {
            using var db = _context.CreateDatabase();
            var state = db.Query<ArangoStateDocument>()
                .FirstOrDefault(s => s.Id == stateId);

            if (state?.AlliedStateIds == null)
                return new List<State>().AsReadOnly();

            var allyDocuments = db.Query<ArangoStateDocument>()
                .Where(s => state.AlliedStateIds.Contains(s.Id))
                .ToList();

            return allyDocuments
                .Select(d => ToDomain(d))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<State>> GetAtWarWithAsync(string stateId, CancellationToken cancellationToken = default)
    {
        if (stateId is null) throw new ArgumentNullException(nameof(stateId));

        return Task.Run<IReadOnlyList<State>>(() =>
        {
            using var db = _context.CreateDatabase();
            var state = db.Query<ArangoStateDocument>()
                .FirstOrDefault(s => s.Id == stateId);

            if (state?.AtWarWithStateIds == null)
                return new List<State>().AsReadOnly();

            var warDocuments = db.Query<ArangoStateDocument>()
                .Where(s => state.AtWarWithStateIds.Contains(s.Id))
                .ToList();

            return warDocuments
                .Select(d => ToDomain(d))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<State>> GetVassalsAsync(string stateId, CancellationToken cancellationToken = default)
    {
        if (stateId is null) throw new ArgumentNullException(nameof(stateId));

        return Task.Run<IReadOnlyList<State>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoStateDocument>()
                .Where(s => s.SuzerainStateId == stateId)
                .ToList();

            return documents
                .Select(d => ToDomain(d))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<State> CreateAsync(State state, CancellationToken cancellationToken = default)
    {
        if (state is null) throw new ArgumentNullException(nameof(state));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = ToDocument(state);
            db.Insert<ArangoStateDocument>(document);
            return state;
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task UpdateAsync(State state, CancellationToken cancellationToken = default)
    {
        if (state is null) throw new ArgumentNullException(nameof(state));

        return Task.Run(() =>
        {
            using var db = _context.CreateDatabase();
            var document = ToDocument(state);
            db.UpdateById<ArangoStateDocument>(document.Key, document);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<State>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run<IReadOnlyList<State>>(() =>
        {
            using var db = _context.CreateDatabase();
            var documents = db.Query<ArangoStateDocument>().ToList();

            return documents
                .Select(d => ToDomain(d))
                .ToList()
                .AsReadOnly();
        }, cancellationToken);
    }
}
