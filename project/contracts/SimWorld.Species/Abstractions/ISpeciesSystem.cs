using System.Threading.Tasks;

namespace SimWorld.Species.Abstractions;

/// <summary>
/// Defines the interface for the Species ECS system responsible for simulating
/// species evolution, population dynamics, and speciation events.
/// </summary>
/// <remarks>
/// The species system is responsible for:
/// <list type="bullet">
/// <item>Simulating population growth and decline</item>
/// <item>Processing species migration and dispersal</item>
/// <item>Detecting speciation events (geographic isolation, niche divergence)</item>
/// <item>Emitting species events (Speciation, Extinction, Bottleneck, Hybridization)</item>
/// <item>Responding to climate and habitat changes via causality engine</item>
/// </list>
/// </remarks>
public interface ISpeciesSystem
{
    /// <summary>
    /// Updates the species state of the world for one simulation time step.
    /// </summary>
    /// <param name="world">The world context containing metadata and current state.</param>
    /// <param name="deltaTime">The time step duration in canonical units.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task UpdateAsync(SimWorld.Abstractions.World world, float deltaTime);
}
