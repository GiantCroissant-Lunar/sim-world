namespace SimWorld.Abstractions.Ecs;

/// <summary>
/// Interface for the Physical World simulation domain.
/// Handles continuous, numeric, high-frequency simulation of terrain and climate.
/// </summary>
/// <remarks>
/// Per RFC-012 §3.1.1, the Physical World includes:
/// - Tectonics and plate movement
/// - Erosion
/// - Climate fields (temperature, moisture, pressure)
/// - Hydrology (rivers, lakes)
/// - Vegetation grids
///
/// This world often uses GPU-backed processing and operates at high frequency
/// (per-epoch in tight loops or GPU-dispatched batches).
/// </remarks>
public interface IPhysicalWorld : ISimWorld
{
    /// <summary>
    /// Gets the number of epochs to run per orchestrator cycle.
    /// </summary>
    int EpochsPerCycle { get; }

    /// <summary>
    /// Initializes heightfield data from the configured terrain source.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Events describing the initialization.</returns>
    Task<IReadOnlyList<WorldEvent>> InitializeHeightfieldAsync(CancellationToken ct = default);
}
