namespace SimWorld.Geology.Abstractions;

/// <summary>
/// Source kind for a terrain keyframe.
/// Defines whether the keyframe data comes from external datasets or procedural snapshots.
/// </summary>
public enum TerrainKeyframeSourceKind
{
    /// <summary>
    /// DEM/PaleoDEM import from external dataset (e.g., SRTM, PaleoDEM).
    /// The heightfield data is loaded from an external source file.
    /// </summary>
    ExternalDataset,

    /// <summary>
    /// Snapshot of fully simulated terrain at a point in time.
    /// The heightfield data was captured from the simulation state.
    /// </summary>
    ProceduralSnapshot
}
