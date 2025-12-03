using System.Threading;
using System.Threading.Tasks;

namespace SimWorld.Abstractions.WorldCreation;

/// <summary>
/// Orchestrates world creation from configuration to simulation-ready state.
/// </summary>
public interface IWorldCreationPipeline
{
    /// <summary>
    /// Create a new world from configuration.
    /// </summary>
    Task<WorldCreationResult> CreateWorldAsync(
        WorldCreationConfig config,
        CancellationToken ct = default);

    /// <summary>
    /// Validate an existing world is simulation-ready.
    /// </summary>
    Task<WorldValidationResult> ValidateWorldAsync(
        string worldId,
        CancellationToken ct = default);
}
