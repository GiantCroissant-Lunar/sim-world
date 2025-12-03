using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Abstractions.Political;

/// <summary>
/// Repository for managing state entities.
/// </summary>
public interface IStateRepository
{
    /// <summary>
    /// Gets a state by its ID.
    /// </summary>
    Task<State?> GetAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets states with a specific dominant culture.
    /// </summary>
    Task<IReadOnlyList<State>> GetByCultureAsync(string cultureId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets states that control a specific region.
    /// </summary>
    Task<IReadOnlyList<State>> GetByRegionAsync(string regionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets allied states for a given state.
    /// </summary>
    Task<IReadOnlyList<State>> GetAlliesAsync(string stateId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets states at war with a given state.
    /// </summary>
    Task<IReadOnlyList<State>> GetAtWarWithAsync(string stateId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets vassal states for a given state.
    /// </summary>
    Task<IReadOnlyList<State>> GetVassalsAsync(string stateId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new state.
    /// </summary>
    Task<State> CreateAsync(State state, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing state.
    /// </summary>
    Task UpdateAsync(State state, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all states.
    /// </summary>
    Task<IReadOnlyList<State>> GetAllAsync(CancellationToken cancellationToken = default);
}
