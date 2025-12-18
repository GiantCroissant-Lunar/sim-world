namespace SimWorld.Geology.Abstractions;

/// <summary>
/// Plate tectonics simulation constants.
/// </summary>
public static class TectonicsConstants
{
    /// <summary>
    /// Oceanic crust density (kg/m³).
    /// </summary>
    public const double OceanicCrustDensity = 3000.0;

    /// <summary>
    /// Continental crust density (kg/m³).
    /// </summary>
    public const double ContinentalCrustDensity = 2700.0;

    /// <summary>
    /// Mantle density (kg/m³).
    /// </summary>
    public const double MantleDensity = 3300.0;

    /// <summary>
    /// Average plate velocity in mm/year (real-world reference).
    /// </summary>
    public const double AvgPlateVelocityMmYear = 50.0;

    /// <summary>
    /// Collision uplift rate in m/100ky.
    /// </summary>
    public const double CollisionUpliftRate = 100.0;

    /// <summary>
    /// Subduction rate in mm/year.
    /// </summary>
    public const double SubductionRate = 50.0;

    /// <summary>
    /// Rift spreading rate in mm/year.
    /// </summary>
    public const double RiftSpreadingRate = 25.0;

    /// <summary>
    /// Volcanic hotspot radius in CLU.
    /// </summary>
    public const double HotspotRadiusClu = 100.0;
}
