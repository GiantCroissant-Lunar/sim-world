using System.Threading.Tasks;

namespace SimWorld.Geology.Abstractions;

/// <summary>
/// Defines the interface for the Geology ECS system responsible for simulating
/// geological processes including plate tectonics, erosion, and terrain evolution.
/// </summary>
/// <remarks>
/// The geology system is responsible for:
/// <list type="bullet">
/// <item>Simulating tectonic plate movements and interactions</item>
/// <item>Processing erosion and sedimentation</item>
/// <item>Managing heightfield evolution</item>
/// <item>Emitting geological events (PlateUplift, VolcanicEruption, ErosionEpochSummary, etc.)</item>
/// <item>Applying significance policies to filter minor geological changes</item>
/// </list>
/// </remarks>
public interface IGeologySystem
{
    /// <summary>
    /// Updates the geological state of the world for one simulation time step.
    /// </summary>
    /// <param name="world">The world context containing metadata and current state.</param>
    /// <param name="deltaTime">The time step duration in canonical units.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <remarks>
    /// This method orchestrates:
    /// <list type="number">
    /// <item>Heightfield simulation (tectonic + erosion)</item>
    /// <item>Event detection and filtering</item>
    /// <item>Event emission with hash chaining</item>
    /// </list>
    /// </remarks>
    Task UpdateAsync(SimWorld.Abstractions.World world, float deltaTime);
}
