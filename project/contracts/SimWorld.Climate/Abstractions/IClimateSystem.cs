using System.Threading.Tasks;

namespace SimWorld.Climate.Abstractions;

/// <summary>
/// Defines the interface for the Climate ECS system responsible for simulating
/// climate processes including temperature, precipitation, and climate events.
/// </summary>
/// <remarks>
/// The climate system is responsible for:
/// <list type="bullet">
/// <item>Simulating global and regional temperature patterns</item>
/// <item>Processing precipitation and moisture cycles</item>
/// <item>Detecting and emitting climate events (DroughtStart, IceAgeOnset, ClimateShift, etc.)</item>
/// <item>Managing Köppen climate classification updates</item>
/// <item>Applying significance policies to filter minor climate changes</item>
/// </list>
/// </remarks>
public interface IClimateSystem
{
    /// <summary>
    /// Updates the climate state of the world for one simulation time step.
    /// </summary>
    /// <param name="world">The world context containing metadata and current state.</param>
    /// <param name="deltaTime">The time step duration in canonical units.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task UpdateAsync(SimWorld.Abstractions.World world, float deltaTime);
}
