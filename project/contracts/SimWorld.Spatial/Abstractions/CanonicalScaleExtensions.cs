namespace SimWorld.Spatial.Abstractions;

/// <summary>
/// Extension methods for converting between canonical units and real-world measurements.
/// </summary>
public static class CanonicalScaleExtensions
{
    /// <summary>
    /// Convert canonical length to meters using world scale.
    /// </summary>
    /// <param name="length">The canonical length to convert.</param>
    /// <param name="scale">The world scale defining conversion.</param>
    /// <returns>Length in meters.</returns>
    public static double ToMeters(this CanonicalLength length, CanonicalScale scale)
        => length.Value * scale.LengthInMeters;

    /// <summary>
    /// Convert meters to canonical length using world scale.
    /// </summary>
    /// <param name="meters">The length in meters to convert.</param>
    /// <param name="scale">The world scale defining conversion.</param>
    /// <returns>Canonical length equivalent.</returns>
    public static CanonicalLength FromMeters(double meters, CanonicalScale scale)
        => new(meters / scale.LengthInMeters);

    /// <summary>
    /// Convert canonical area to square meters.
    /// </summary>
    /// <param name="area">The canonical area to convert.</param>
    /// <param name="scale">The world scale defining conversion.</param>
    /// <returns>Area in square meters.</returns>
    public static double ToSquareMeters(this CanonicalArea area, CanonicalScale scale)
        => area.Value * scale.LengthInMeters * scale.LengthInMeters;

    /// <summary>
    /// Convert canonical area to square kilometers.
    /// </summary>
    /// <param name="area">The canonical area to convert.</param>
    /// <param name="scale">The world scale defining conversion.</param>
    /// <returns>Area in square kilometers.</returns>
    public static double ToSquareKilometers(this CanonicalArea area, CanonicalScale scale)
        => area.ToSquareMeters(scale) / 1_000_000.0;

    /// <summary>
    /// Convert canonical length to kilometers for display.
    /// </summary>
    /// <param name="length">The canonical length to convert.</param>
    /// <param name="scale">The world scale defining conversion.</param>
    /// <returns>Length in kilometers.</returns>
    public static double ToKilometers(this CanonicalLength length, CanonicalScale scale)
        => length.ToMeters(scale) / 1000.0;

    /// <summary>
    /// Convert square kilometers to canonical area.
    /// </summary>
    /// <param name="squareKilometers">The area in square kilometers to convert.</param>
    /// <param name="scale">The world scale defining conversion.</param>
    /// <returns>Canonical area equivalent.</returns>
    public static CanonicalArea FromSquareKilometers(double squareKilometers, CanonicalScale scale)
    {
        var metersPerClu = scale.LengthInMeters;
        var km2PerClu2 = (metersPerClu * metersPerClu) / 1_000_000.0;
        return new CanonicalArea(squareKilometers / km2PerClu2);
    }

    /// <summary>
    /// Convert kilometers to canonical length.
    /// </summary>
    /// <param name="kilometers">The distance in kilometers to convert.</param>
    /// <param name="scale">The world scale defining conversion.</param>
    /// <returns>Canonical length equivalent.</returns>
    public static CanonicalLength FromKilometers(double kilometers, CanonicalScale scale)
        => FromMeters(kilometers * 1000.0, scale);

    /// <summary>
    /// Convert lat/lon to canonical coordinates (for Earth-like worlds).
    /// Assumes equirectangular projection centered at (0,0).
    /// </summary>
    /// <param name="lat">Latitude in degrees.</param>
    /// <param name="lon">Longitude in degrees.</param>
    /// <param name="scale">The world scale defining conversion.</param>
    /// <returns>Canonical coordinates (x, y).</returns>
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
    /// <param name="x">X coordinate in canonical units.</param>
    /// <param name="y">Y coordinate in canonical units.</param>
    /// <param name="scale">The world scale defining conversion.</param>
    /// <returns>Latitude and longitude in degrees.</returns>
    public static (double lat, double lon) CluToLatLon(
        double x, double y, CanonicalScale scale)
    {
        var radiusClu = scale.WorldRadius.Value;
        var lon = x / radiusClu * 180.0 / Math.PI;
        var lat = y / radiusClu * 180.0 / Math.PI;
        return (lat, lon);
    }
}
