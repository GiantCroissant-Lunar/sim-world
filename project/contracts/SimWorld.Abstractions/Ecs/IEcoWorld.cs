namespace SimWorld.Abstractions.Ecs;

/// <summary>
/// Interface for the Ecological World simulation domain.
/// Handles population-level ecological simulation.
/// </summary>
/// <remarks>
/// Per RFC-012 §3.1.2, the Eco World includes:
/// - Species populations per region
/// - Carrying capacity calculations
/// - Migration between regions
/// - Food web interactions (trophic levels)
/// - Extinction checks
/// - Speciation trigger detection
///
/// This world runs at medium frequency (e.g., 1 eco-step per N physical epochs).
/// </remarks>
public interface IEcoWorld : ISimWorld
{
    /// <summary>
    /// Gets the number of eco-ticks to run per orchestrator cycle.
    /// </summary>
    int TicksPerCycle { get; }
}
