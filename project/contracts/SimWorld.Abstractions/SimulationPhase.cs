namespace SimWorld.Abstractions;

/// <summary>
/// Phases of world simulation, representing major temporal and complexity transitions.
/// Each phase operates at a different time scale and focuses on different domain layers.
/// </summary>
public enum SimulationPhase
{
    /// <summary>
    /// Geological phase: Formation of continents, mountains, rivers.
    /// Time scale: millions of years per tick.
    /// Primary domains: Geology, Hydrology, Climate.
    /// </summary>
    Geological,

    /// <summary>
    /// Biological phase: Evolution of species, ecosystem development.
    /// Time scale: thousands of years per tick.
    /// Primary domains: Species, basic ecological interactions.
    /// </summary>
    Biological,

    /// <summary>
    /// Cultural phase: Development of cultures, languages, settlements.
    /// Time scale: hundreds of years per tick.
    /// Primary domains: Culture, Language, Settlement.
    /// </summary>
    Cultural,

    /// <summary>
    /// Political phase: Formation of states, diplomacy, trade.
    /// Time scale: decades per tick.
    /// Primary domains: Political, trade routes, alliances.
    /// </summary>
    Political,

    /// <summary>
    /// Historical phase: Detailed year-by-year simulation.
    /// Time scale: years per tick.
    /// Primary domains: All domains with detailed event logging.
    /// </summary>
    Historical
}
