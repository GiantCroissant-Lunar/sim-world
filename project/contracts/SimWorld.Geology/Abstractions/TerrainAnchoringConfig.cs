namespace SimWorld.Geology.Abstractions;

/// <summary>
/// Configuration for how simulation anchors to keyframe terrain.
/// All distances are in canonical units (RFC-004).
/// </summary>
/// <remarks>
/// Anchoring controls how the simulated heightfield is pulled towards the target
/// keyframe heightfield during interpolation. The strength and drift parameters
/// allow tuning between fully procedural (no anchoring) and fully locked (exact match).
/// </remarks>
public record TerrainAnchoringConfig
{
    /// <summary>
    /// Strength of anchoring: 0.0 (no anchoring) to 1.0 (hard anchoring).
    /// </summary>
    /// <remarks>
    /// At 0.0, the simulation evolves freely without constraint.
    /// At 1.0, the terrain is forced to match the interpolated keyframe exactly.
    /// Values between 0.3-0.7 give "Earth-like, but with procedural variation".
    /// </remarks>
    public float AnchorStrength { get; init; }

    /// <summary>
    /// Maximum allowed deviation from target in canonical length units (CLU).
    /// </summary>
    /// <remarks>
    /// This clamps the per-cell difference between simulated and target elevation.
    /// A value of 0 with AnchorStrength 1.0 means terrain equals blended keyframe exactly.
    /// </remarks>
    public float MaxDriftClu { get; init; }

    /// <summary>
    /// If true, do not allow sign changes (land↔ocean) from anchoring alone.
    /// Only tectonics/erosion can cause coastal changes.
    /// </summary>
    public bool LockBathymetry { get; init; }

    /// <summary>
    /// Default anchoring configuration with moderate strength.
    /// </summary>
    public static TerrainAnchoringConfig Default => new()
    {
        AnchorStrength = 0.5f,
        MaxDriftClu = 2.0f,
        LockBathymetry = true
    };

    /// <summary>
    /// No anchoring - terrain evolves freely.
    /// </summary>
    public static TerrainAnchoringConfig None => new()
    {
        AnchorStrength = 0.0f,
        MaxDriftClu = float.MaxValue,
        LockBathymetry = false
    };

    /// <summary>
    /// Hard anchoring - terrain matches keyframe exactly.
    /// </summary>
    public static TerrainAnchoringConfig Hard => new()
    {
        AnchorStrength = 1.0f,
        MaxDriftClu = 0.0f,
        LockBathymetry = true
    };
}
