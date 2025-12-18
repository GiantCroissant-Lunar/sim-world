using SimWorld.Spatial.Abstractions;

namespace SimWorld.Abstractions;

/// <summary>
/// Utility conversions between canonical simulation ticks and approximate Earth years.
/// </summary>
public static class CanonicalTimeConversions
{
    /// <summary>
    /// Converts a number of ticks to years for the specified simulation phase.
    /// </summary>
    public static double TicksToYears(long ticks, SimulationPhase phase)
    {
        if (ticks < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ticks), ticks, "Ticks must be >= 0.");
        }

        return ticks * (double)GetYearsPerTick(phase);
    }

    /// <summary>
    /// Converts a number of years to ticks for the specified simulation phase.
    /// </summary>
    /// <remarks>
    /// This uses integer division (floor) when <paramref name="years"/> is not evenly divisible by the tick size.
    /// </remarks>
    public static long YearsToTicks(long years, SimulationPhase phase)
    {
        if (years < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(years), years, "Years must be >= 0.");
        }

        var yearsPerTick = GetYearsPerTick(phase);
        return yearsPerTick == 0 ? 0 : years / yearsPerTick;
    }

    private static long GetYearsPerTick(SimulationPhase phase)
    {
        return phase switch
        {
            SimulationPhase.Geological => EarthDefaults.TickRates.GeologicalTickYears,
            SimulationPhase.Biological => EarthDefaults.TickRates.BiologicalTickYears,
            SimulationPhase.Cultural => EarthDefaults.TickRates.CulturalTickYears,
            SimulationPhase.Political => EarthDefaults.TickRates.PoliticalTickYears,
            SimulationPhase.Historical => EarthDefaults.TickRates.HistoricalTickYears,
            _ => throw new ArgumentOutOfRangeException(nameof(phase), phase, "Unsupported simulation phase.")
        };
    }
}
