namespace SimWorld.Political;

/// <summary>
/// Repository for managing state aggregates.
/// </summary>
public interface IStateRepository
{
    Task<State?> GetAsync(string id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<State>> GetByCultureAsync(string cultureId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<State>> GetByRegionAsync(string regionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<State>> GetAlliesAsync(string stateId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<State>> GetAtWarWithAsync(string stateId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<State>> GetVassalsAsync(string stateId, CancellationToken cancellationToken = default);
    Task<State> CreateAsync(State state, CancellationToken cancellationToken = default);
    Task UpdateAsync(State state, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<State>> GetAllAsync(CancellationToken cancellationToken = default);
}
