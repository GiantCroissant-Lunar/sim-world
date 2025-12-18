using SimWorld.Spatial.Abstractions;

namespace SimWorld.Core.Utilities;

/// <summary>
/// Utility for importing real-world data into canonical units.
/// </summary>
/// <remarks>
/// <para>
/// <b>IMPORTANT:</b> All methods in this class assume <b>1 CLU = 1 meter</b> unless
/// a <see cref="CanonicalScale"/> is explicitly provided. This means imported values
/// are expressed in "canonical-meter" units.
/// </para>
/// <para>
/// For worlds with different scale mappings (e.g., 1 CLU = 1 km), either:
/// <list type="bullet">
/// <item>Use the overloads that accept <see cref="CanonicalScale"/> for automatic conversion</item>
/// <item>Manually rescale values using <see cref="CanonicalScaleExtensions.FromMeters"/> at world creation</item>
/// </list>
/// </para>
/// <para>
/// Per RFC-004 §2.7.9, this class provides consistent real-world data import.
/// </para>
/// </remarks>
public static class RealWorldImporter
{
    /// <summary>
    /// Imports elevation from meters to canonical length.
    /// Assumes 1 CLU = 1 meter. For different scales, use the overload with CanonicalScale.
    /// </summary>
    /// <param name="meters">Elevation in meters above sea level.</param>
    /// <returns>Elevation as canonical length (in meters, assuming 1 CLU = 1m).</returns>
    public static CanonicalLength ImportElevation(double meters)
    {
        return new CanonicalLength(meters);
    }

    /// <summary>
    /// Imports elevation from meters to canonical length using the world's scale.
    /// </summary>
    /// <param name="meters">Elevation in meters above sea level.</param>
    /// <param name="scale">The world's canonical scale definition.</param>
    /// <returns>Elevation as canonical length in the world's scale.</returns>
    public static CanonicalLength ImportElevation(double meters, CanonicalScale scale)
    {
        return CanonicalScaleExtensions.FromMeters(meters, scale);
    }

    /// <summary>
    /// Imports distance from kilometers to canonical length.
    /// Assumes 1 CLU = 1 meter. For different scales, use the overload with CanonicalScale.
    /// </summary>
    /// <param name="kilometers">Distance in kilometers.</param>
    /// <returns>Distance as canonical length (in meters, assuming 1 CLU = 1m).</returns>
    public static CanonicalLength ImportDistanceKm(double kilometers)
    {
        return new CanonicalLength(kilometers * 1000.0);
    }

    /// <summary>
    /// Imports distance from kilometers to canonical length using the world's scale.
    /// </summary>
    /// <param name="kilometers">Distance in kilometers.</param>
    /// <param name="scale">The world's canonical scale definition.</param>
    /// <returns>Distance as canonical length in the world's scale.</returns>
    public static CanonicalLength ImportDistanceKm(double kilometers, CanonicalScale scale)
    {
        return CanonicalScaleExtensions.FromMeters(kilometers * 1000.0, scale);
    }

    /// <summary>
    /// Imports distance from meters to canonical length.
    /// Assumes 1 CLU = 1 meter. For different scales, use the overload with CanonicalScale.
    /// </summary>
    /// <param name="meters">Distance in meters.</param>
    /// <returns>Distance as canonical length (in meters, assuming 1 CLU = 1m).</returns>
    public static CanonicalLength ImportDistanceM(double meters)
    {
        return new CanonicalLength(meters);
    }

    /// <summary>
    /// Imports distance from meters to canonical length using the world's scale.
    /// </summary>
    /// <param name="meters">Distance in meters.</param>
    /// <param name="scale">The world's canonical scale definition.</param>
    /// <returns>Distance as canonical length in the world's scale.</returns>
    public static CanonicalLength ImportDistanceM(double meters, CanonicalScale scale)
    {
        return CanonicalScaleExtensions.FromMeters(meters, scale);
    }

    /// <summary>
    /// Imports area from square kilometers to canonical area.
    /// Assumes 1 CLU = 1 meter. For different scales, use the overload with CanonicalScale.
    /// </summary>
    /// <param name="squareKilometers">Area in square kilometers.</param>
    /// <returns>Area as canonical area (in square meters, assuming 1 CLU = 1m).</returns>
    public static CanonicalArea ImportAreaKm2(double squareKilometers)
    {
        return new CanonicalArea(squareKilometers * 1000000.0);
    }

    /// <summary>
    /// Imports area from square kilometers to canonical area using the world's scale.
    /// </summary>
    /// <param name="squareKilometers">Area in square kilometers.</param>
    /// <param name="scale">The world's canonical scale definition.</param>
    /// <returns>Area as canonical area in the world's scale.</returns>
    public static CanonicalArea ImportAreaKm2(double squareKilometers, CanonicalScale scale)
    {
        var squareMeters = squareKilometers * 1_000_000.0;
        var clu2PerM2 = 1.0 / (scale.LengthInMeters * scale.LengthInMeters);
        return new CanonicalArea(squareMeters * clu2PerM2);
    }

    /// <summary>
    /// Imports area from square meters to canonical area.
    /// Assumes 1 CLU = 1 meter. For different scales, use the overload with CanonicalScale.
    /// </summary>
    /// <param name="squareMeters">Area in square meters.</param>
    /// <returns>Area as canonical area (in square meters, assuming 1 CLU = 1m).</returns>
    public static CanonicalArea ImportAreaM2(double squareMeters)
    {
        return new CanonicalArea(squareMeters);
    }

    /// <summary>
    /// Imports area from square meters to canonical area using the world's scale.
    /// </summary>
    /// <param name="squareMeters">Area in square meters.</param>
    /// <param name="scale">The world's canonical scale definition.</param>
    /// <returns>Area as canonical area in the world's scale.</returns>
    public static CanonicalArea ImportAreaM2(double squareMeters, CanonicalScale scale)
    {
        var clu2PerM2 = 1.0 / (scale.LengthInMeters * scale.LengthInMeters);
        return new CanonicalArea(squareMeters * clu2PerM2);
    }

    /// <summary>
    /// Imports a point from latitude/longitude in degrees.
    /// Note: This is a simplified projection. For production use,
    /// consider using proper map projections.
    /// </summary>
    /// <param name="latitude">Latitude in degrees (-90 to 90).</param>
    /// <param name="longitude">Longitude in degrees (-180 to 180).</param>
    /// <returns>Point in canonical coordinates.</returns>
    public static (CanonicalLength X, CanonicalLength Y) ImportLatLon(double latitude, double longitude)
    {
        // Simple equirectangular projection
        // X = longitude, Y = latitude
        // In a real system, you'd use proper projections like Mercator
        var x = new CanonicalLength(longitude);
        var y = new CanonicalLength(latitude);
        return (x, y);
    }

    /// <summary>
    /// Imports mountain height from meters to canonical length.
    /// Assumes 1 CLU = 1 meter. For different scales, use ImportElevation with CanonicalScale.
    /// </summary>
    /// <param name="meters">Mountain height in meters.</param>
    /// <returns>Mountain height as canonical length (in meters, assuming 1 CLU = 1m).</returns>
    public static CanonicalLength ImportMountainHeight(double meters)
    {
        return new CanonicalLength(meters);
    }

    /// <summary>
    /// Imports river length from kilometers to canonical length.
    /// Assumes 1 CLU = 1 meter. For different scales, use ImportDistanceKm with CanonicalScale.
    /// </summary>
    /// <param name="kilometers">River length in kilometers.</param>
    /// <returns>River length as canonical length (in meters, assuming 1 CLU = 1m).</returns>
    public static CanonicalLength ImportRiverLength(double kilometers)
    {
        return ImportDistanceKm(kilometers);
    }

    /// <summary>
    /// Imports country area from square kilometers to canonical area.
    /// Assumes 1 CLU = 1 meter. For different scales, use ImportAreaKm2 with CanonicalScale.
    /// </summary>
    /// <param name="squareKilometers">Country area in square kilometers.</param>
    /// <returns>Country area as canonical area (in square meters, assuming 1 CLU = 1m).</returns>
    public static CanonicalArea ImportCountryArea(double squareKilometers)
    {
        return ImportAreaKm2(squareKilometers);
    }

    /// <summary>
    /// Imports ocean depth from meters (negative for depth).
    /// Assumes 1 CLU = 1 meter. For different scales, use the overload with CanonicalScale.
    /// </summary>
    /// <param name="meters">Ocean depth in meters (positive value).</param>
    /// <returns>Ocean depth as canonical length (negative, in meters assuming 1 CLU = 1m).</returns>
    public static CanonicalLength ImportOceanDepth(double meters)
    {
        return new CanonicalLength(-Math.Abs(meters));
    }

    /// <summary>
    /// Imports ocean depth from meters using the world's scale.
    /// </summary>
    /// <param name="meters">Ocean depth in meters (positive value).</param>
    /// <param name="scale">The world's canonical scale definition.</param>
    /// <returns>Ocean depth as canonical length (negative) in the world's scale.</returns>
    public static CanonicalLength ImportOceanDepth(double meters, CanonicalScale scale)
    {
        var depth = CanonicalScaleExtensions.FromMeters(Math.Abs(meters), scale);
        return new CanonicalLength(-depth.Value);
    }

    /// <summary>
    /// Imports atmospheric pressure from hPa to canonical units.
    /// Note: Atmospheric pressure doesn't have a direct canonical unit,
    /// but this provides consistency for real-world data import.
    /// </summary>
    /// <param name="hectoPascals">Pressure in hPa.</param>
    /// <returns>Pressure value (normalized to 0-1 range).</returns>
    public static double ImportAtmosphericPressure(double hectoPascals)
    {
        // Normalize to 0-1 range, where 1013.25 hPa (sea level) = 1.0
        return Math.Max(0, Math.Min(1, hectoPascals / 1013.25));
    }

    /// <summary>
    /// Imports temperature from Celsius to normalized canonical units.
    /// Note: Temperature doesn't have a direct canonical unit,
    /// but this provides consistency for real-world data import.
    /// </summary>
    /// <param name="celsius">Temperature in Celsius.</param>
    /// <returns>Temperature value (normalized to 0-1 range).</returns>
    public static double ImportTemperature(double celsius)
    {
        // Normalize to 0-1 range, where:
        // 0°C = 0.5
        // -50°C = 0.0 (extreme cold)
        // +50°C = 1.0 (extreme hot)
        return Math.Max(0, Math.Min(1, (celsius + 50) / 100));
    }

    /// <summary>
    /// Imports wind speed from km/h to normalized canonical units.
    /// Note: Wind speed doesn't have a direct canonical unit,
    /// but this provides consistency for real-world data import.
    /// </summary>
    /// <param name="kilometersPerHour">Wind speed in km/h.</param>
    /// <returns>Wind speed value (normalized to 0-1 range).</returns>
    public static double ImportWindSpeed(double kilometersPerHour)
    {
        // Normalize to 0-1 range, where:
        // 0 km/h = 0.0
        // 200 km/h = 1.0 (extreme wind)
        return Math.Max(0, Math.Min(1, kilometersPerHour / 200));
    }
}
