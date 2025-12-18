using System;

namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Converts between canonical length units and real-world units.
/// </summary>
public static class CanonicalSpatialConversions
{
    /// <summary>
    /// Convert CLU to meters using world scale.
    /// </summary>
    public static double CluToMeters(double clu, CanonicalScale scale)
        => clu * scale.LengthInMeters;

    /// <summary>
    /// Convert meters to CLU using world scale.
    /// </summary>
    public static double MetersToClu(double meters, CanonicalScale scale)
        => meters / scale.LengthInMeters;

    /// <summary>
    /// Convert CLU to kilometers using world scale.
    /// </summary>
    public static double CluToKilometers(double clu, CanonicalScale scale)
        => clu * scale.LengthInMeters / 1000.0;

    /// <summary>
    /// Convert kilometers to CLU using world scale.
    /// </summary>
    public static double KilometersToClu(double km, CanonicalScale scale)
        => km * 1000.0 / scale.LengthInMeters;

    /// <summary>
    /// Convert CLU² to km² using world scale.
    /// </summary>
    public static double Clu2ToKm2(double clu2, CanonicalScale scale)
    {
        var metersPerClu = scale.LengthInMeters;
        return clu2 * metersPerClu * metersPerClu / 1_000_000.0;
    }

    /// <summary>
    /// Convert lat/lon to canonical coordinates (for Earth-like worlds).
    /// Assumes equirectangular projection centered at (0,0).
    /// </summary>
    public static (double x, double y) LatLonToClu(
        double lat, double lon, CanonicalScale scale)
    {
        var radiusClu = scale.WorldRadius.Value;
        var x = lon * Math.PI / 180.0 * radiusClu;
        var y = lat * Math.PI / 180.0 * radiusClu;
        return (x, y);
    }

    /// <summary>
    /// Convert canonical coordinates to lat/lon (for Earth-like worlds).
    /// </summary>
    public static (double lat, double lon) CluToLatLon(
        double x, double y, CanonicalScale scale)
    {
        var radiusClu = scale.WorldRadius.Value;
        var lon = x / radiusClu * 180.0 / Math.PI;
        var lat = y / radiusClu * 180.0 / Math.PI;
        return (lat, lon);
    }
}
