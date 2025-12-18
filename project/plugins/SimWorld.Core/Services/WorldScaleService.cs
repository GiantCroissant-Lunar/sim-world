using System;
using SimWorld.Abstractions;
using SimWorld.Spatial.Abstractions;

namespace SimWorld.Core.Services;

/// <summary>
/// Service for managing world scale and converting between canonical and display units.
/// </summary>
public class WorldScaleService
{
    private readonly CanonicalScale _scale;

    /// <summary>
    /// Initializes a new WorldScaleService.
    /// </summary>
    /// <param name="scale">The canonical scale for the world.</param>
    public WorldScaleService(CanonicalScale scale)
    {
        _scale = scale ?? throw new ArgumentNullException(nameof(scale));
    }

    /// <summary>
    /// Gets the canonical scale for this world.
    /// </summary>
    public CanonicalScale Scale => _scale;

    /// <summary>
    /// Converts a canonical length to meters.
    /// </summary>
    /// <param name="length">The canonical length.</param>
    /// <returns>The length in meters.</returns>
    public double ToMeters(CanonicalLength length)
    {
        return length.Value * _scale.LengthInMeters;
    }

    /// <summary>
    /// Converts meters to canonical length.
    /// </summary>
    /// <param name="meters">The length in meters.</param>
    /// <returns>The canonical length.</returns>
    public CanonicalLength FromMeters(double meters)
    {
        return new CanonicalLength(meters / _scale.LengthInMeters);
    }

    /// <summary>
    /// Converts a canonical length to kilometers.
    /// </summary>
    /// <param name="length">The canonical length.</param>
    /// <returns>The length in kilometers.</returns>
    public double ToKilometers(CanonicalLength length)
    {
        return ToMeters(length) / 1000.0;
    }

    /// <summary>
    /// Converts kilometers to canonical length.
    /// </summary>
    /// <param name="kilometers">The length in kilometers.</param>
    /// <returns>The canonical length.</returns>
    public CanonicalLength FromKilometers(double kilometers)
    {
        return FromMeters(kilometers * 1000.0);
    }

    /// <summary>
    /// Converts a canonical area to square meters.
    /// </summary>
    /// <param name="area">The canonical area.</param>
    /// <returns>The area in square meters.</returns>
    public double ToSquareMeters(CanonicalArea area)
    {
        return area.Value * _scale.LengthInMeters * _scale.LengthInMeters;
    }

    /// <summary>
    /// Converts square meters to canonical area.
    /// </summary>
    /// <param name="squareMeters">The area in square meters.</param>
    /// <returns>The canonical area.</returns>
    public CanonicalArea FromSquareMeters(double squareMeters)
    {
        var canonicalValue = squareMeters / (_scale.LengthInMeters * _scale.LengthInMeters);
        return new CanonicalArea(canonicalValue);
    }

    /// <summary>
    /// Converts a canonical area to square kilometers.
    /// </summary>
    /// <param name="area">The canonical area.</param>
    /// <returns>The area in square kilometers.</returns>
    public double ToSquareKilometers(CanonicalArea area)
    {
        return ToSquareMeters(area) / 1000000.0;
    }

    /// <summary>
    /// Converts square kilometers to canonical area.
    /// </summary>
    /// <param name="squareKilometers">The area in square kilometers.</param>
    /// <returns>The canonical area.</returns>
    public CanonicalArea FromSquareKilometers(double squareKilometers)
    {
        return FromSquareMeters(squareKilometers * 1000000.0);
    }

    /// <summary>
    /// Formats a canonical length for display using the appropriate unit.
    /// </summary>
    /// <param name="length">The canonical length.</param>
    /// <returns>A formatted string with appropriate units.</returns>
    public string FormatLength(CanonicalLength length)
    {
        var meters = ToMeters(length);

        if (meters < 1000)
        {
            return $"{meters:F1} m";
        }
        else if (meters < 1000000)
        {
            return $"{ToKilometers(length):F1} km";
        }
        else
        {
            return $"{ToKilometers(length) / 1000:F1} Mm";
        }
    }

    /// <summary>
    /// Formats a canonical area for display using the appropriate unit.
    /// </summary>
    /// <param name="area">The canonical area.</param>
    /// <returns>A formatted string with appropriate units.</returns>
    public string FormatArea(CanonicalArea area)
    {
        var squareMeters = ToSquareMeters(area);

        if (squareMeters < 1000000)
        {
            return $"{squareMeters:F1} m²";
        }
        else if (squareMeters < 1000000000000)
        {
            return $"{ToSquareKilometers(area):F1} km²";
        }
        else
        {
            return $"{ToSquareKilometers(area) / 1000000:F1} Mm²";
        }
    }

    /// <summary>
    /// Gets the scale-appropriate precision for coordinate display.
    /// </summary>
    /// <returns>The number of decimal places to use for coordinates.</returns>
    public int GetCoordinatePrecision()
    {
        // Smaller scales need more precision
        if (_scale.LengthInMeters < 1)
            return 6;  // Sub-meter scale
        if (_scale.LengthInMeters < 100)
            return 4;  // Sub-kilometer scale
        if (_scale.LengthInMeters < 10000)
            return 2;  // Regional scale
        return 0;  // Continental/global scale
    }
}
