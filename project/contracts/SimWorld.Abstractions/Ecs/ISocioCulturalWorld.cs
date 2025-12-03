namespace SimWorld.Abstractions.Ecs;

/// <summary>
/// Interface for the Socio-Cultural World simulation domain.
/// Handles discrete simulation of cultures, politics, and language.
/// </summary>
/// <remarks>
/// Per RFC-012 §3.1.3, the Socio-Cultural World includes:
/// - Cultures and cultural traits
/// - States and political entities
/// - Settlements and population
/// - Conflicts and wars
/// - Trade routes
/// - Language evolution and linguistic pressure
///
/// This world runs at low frequency (per-year) or is event-driven
/// ("run when we have new inputs").
/// </remarks>
public interface ISocioCulturalWorld : ISimWorld
{
    /// <summary>
    /// Gets the number of socio-cultural ticks to run per orchestrator cycle.
    /// </summary>
    int TicksPerCycle { get; }
}
