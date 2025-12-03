namespace SimWorld.Abstractions.Geology;

/// <summary>
/// Terrain source kinds for world/region configuration.
/// Defines how the terrain heightfield is initialized and managed.
/// </summary>
public enum TerrainSourceKind
{
    /// <summary>
    /// Heightfield is generated entirely by tectonic and erosion simulation (default).
    /// </summary>
    ProceduralTectonics,

    /// <summary>
    /// Heightfield is imported from external data (e.g., DEM, SRTM, PaleoDEM) and treated as authoritative.
    /// Tectonic processes that would modify elevation are disabled.
    /// </summary>
    ExternalHeightfieldFixed,

    /// <summary>
    /// Heightfield is imported from external data as the initial condition.
    /// Tectonics and erosion may modify elevation thereafter.
    /// </summary>
    ExternalHeightfieldSeeded,

    /// <summary>
    /// Terrain is defined by a timeline of terrain keyframes.
    /// Tectonics/erosion interpolate/extrapolate between them with configurable anchoring.
    /// See RFC-015 for details.
    /// </summary>
    ExternalKeyframed
}
