using SimWorld.Abstractions;

namespace SimWorld.Abstractions.Space;

/// <summary>
/// Converts between canonical ticks and real-world time units.
/// </summary>
public static class CanonicalTimeConversions
{
    /// <summary>
    /// Convert ticks to years based on current simulation phase.
    /// </summary>
    public static double TicksToYears(long ticks, SimulationPhase phase)
    {
        var yearsPerTick = phase switch
        {
            SimulationPhase.Geological => EarthDefaults.TickRates.GeologicalTickYears,
            SimulationPhase.Biological => EarthDefaults.TickRates.BiologicalTickYears,
            SimulationPhase.Cultural => EarthDefaults.TickRates.CulturalTickYears,
            SimulationPhase.Political => EarthDefaults.TickRates.PoliticalTickYears,
            SimulationPhase.Historical => EarthDefaults.TickRates.HistoricalTickYears,
            _ => 1
        };
        return ticks * yearsPerTick;
    }

    /// <summary>
    /// Convert years to ticks based on current simulation phase.
    /// </summary>
    public static long YearsToTicks(double years, SimulationPhase phase)
    {
        var yearsPerTick = phase switch
        {
            SimulationPhase.Geological => EarthDefaults.TickRates.GeologicalTickYears,
            SimulationPhase.Biological => EarthDefaults.TickRates.BiologicalTickYears,
            SimulationPhase.Cultural => EarthDefaults.TickRates.CulturalTickYears,
            SimulationPhase.Political => EarthDefaults.TickRates.PoliticalTickYears,
            SimulationPhase.Historical => EarthDefaults.TickRates.HistoricalTickYears,
            _ => 1
        };
        return (long)(years / yearsPerTick);
    }

    /// <summary>
    /// Format tick as human-readable geological time.
    /// </summary>
    public static string FormatGeologicalTime(long tick)
    {
        var years = tick * EarthDefaults.TickRates.GeologicalTickYears;
        return years switch
        {
            >= 1_000_000_000 => $"{years / 1_000_000_000.0:F1} billion years",
            >= 1_000_000 => $"{years / 1_000_000.0:F1} million years",
            >= 1_000 => $"{years / 1_000.0:F1} thousand years",
            _ => $"{years} years"
        };
    }
}
