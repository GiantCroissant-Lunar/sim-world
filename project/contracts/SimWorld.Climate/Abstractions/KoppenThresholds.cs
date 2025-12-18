namespace SimWorld.Climate.Abstractions;

/// <summary>
/// Köppen climate classification thresholds.
/// </summary>
public static class KoppenThresholds
{
    // Temperature thresholds (°C)
    public const double HotMonthThreshold = 10.0;
    public const double ColdMonthThreshold = -3.0;
    public const double TropicalMinTemp = 18.0;
    public const double PolarMaxTemp = 10.0;

    // Precipitation thresholds (mm/year)
    public const double AridThresholdMm = 250.0;
    public const double SemiAridThresholdMm = 500.0;

    /// <summary>
    /// Determine Köppen classification from temperature and rainfall.
    /// </summary>
    public static string Classify(double avgTempC, double annualRainfallMm, double tempRangeC)
    {
        // A: Tropical (coldest month ≥ 18°C)
        if (avgTempC >= TropicalMinTemp)
        {
            if (annualRainfallMm >= 2000) return "Af"; // Rainforest
            if (annualRainfallMm >= 1000) return "Am"; // Monsoon
            return "Aw"; // Savanna
        }

        // B: Arid
        if (annualRainfallMm < AridThresholdMm)
        {
            if (avgTempC >= 18) return "BWh"; // Hot desert
            return "BWk"; // Cold desert
        }
        if (annualRainfallMm < SemiAridThresholdMm)
        {
            if (avgTempC >= 18) return "BSh"; // Hot steppe
            return "BSk"; // Cold steppe
        }

        // E: Polar (warmest month < 10°C)
        if (avgTempC + tempRangeC / 2 < PolarMaxTemp)
        {
            if (avgTempC + tempRangeC / 2 < 0) return "EF"; // Ice cap
            return "ET"; // Tundra
        }

        // C: Temperate (coldest month > -3°C)
        if (avgTempC - tempRangeC / 2 > ColdMonthThreshold)
        {
            if (annualRainfallMm >= 1000) return "Cfa"; // Humid subtropical
            return "Cfb"; // Oceanic
        }

        // D: Continental (coldest month ≤ -3°C)
        if (avgTempC - tempRangeC / 2 <= ColdMonthThreshold)
        {
            if (annualRainfallMm >= 600) return "Dfa"; // Hot-summer humid
            return "Dfb"; // Warm-summer humid
        }

        return "Cfb"; // Default to temperate oceanic
    }
}
