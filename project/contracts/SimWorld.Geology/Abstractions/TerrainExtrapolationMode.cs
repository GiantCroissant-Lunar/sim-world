namespace SimWorld.Geology.Abstractions;

/// <summary>
/// How to handle simulation beyond the last keyframe in ExternalKeyframed mode.
/// </summary>
public enum TerrainExtrapolationMode
{
    /// <summary>
    /// Hold the last keyframe's terrain state without further changes.
    /// Tectonics and erosion are frozen.
    /// </summary>
    HoldLastKeyframe,

    /// <summary>
    /// Allow free tectonic simulation after the last keyframe.
    /// Terrain continues to evolve naturally beyond the defined timeline.
    /// </summary>
    FreeTectonics
}
