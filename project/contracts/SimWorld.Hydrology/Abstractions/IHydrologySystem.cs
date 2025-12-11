using System.Threading.Tasks;

namespace SimWorld.Hydrology.Abstractions;

/// <summary>
/// Defines the interface for the Hydrology ECS system responsible for simulating
/// hydrological processes including rivers, lakes, and water flow.
/// </summary>
/// <remarks>
/// The hydrology system is responsible for:
/// <list type="bullet">
/// <item>Simulating river formation and flow</item>
/// <item>Processing lake and watershed dynamics</item>
/// <item>Managing sediment transport and deposition</item>
/// <item>Emitting hydrological events (RiverFormed, LakeFormed, FloodEvent, etc.)</item>
/// <item>Applying significance policies to filter minor hydrological changes</item>
/// </list>
/// </remarks>
public interface IHydrologySystem
{
    /// <summary>
    /// Updates the hydrological state of the world for one simulation time step.
    /// </summary>
    /// <param name="world">The world context containing metadata and current state.</param>
    /// <param name="deltaTime">The time step duration in canonical units.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task UpdateAsync(SimWorld.Abstractions.World world, float deltaTime);
}
