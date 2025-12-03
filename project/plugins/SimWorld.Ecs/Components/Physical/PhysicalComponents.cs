namespace SimWorld.Ecs.Components.Physical;

/// <summary>
/// References a region in the RFC-008 spatial hierarchy.
/// </summary>
/// <param name="RegionId">The region identifier.</param>
public readonly record struct RegionRef(string RegionId);

/// <summary>
/// References a grid cell in the build-world GridOverlayCell system.
/// </summary>
/// <param name="X">X coordinate of the grid cell.</param>
/// <param name="Y">Y coordinate of the grid cell.</param>
public readonly record struct GridCellRef(int X, int Y);

/// <summary>
/// References a heightfield buffer for terrain data.
/// </summary>
/// <param name="BufferIndex">Index into the GPU heightfield buffer.</param>
public readonly record struct HeightFieldRef(int BufferIndex);

/// <summary>
/// Tags an entity as belonging to a tectonic plate.
/// </summary>
/// <param name="PlateId">The tectonic plate identifier.</param>
public readonly record struct PlateTag(string PlateId);

/// <summary>
/// Climate data for a cell or region.
/// </summary>
/// <param name="Temperature">Temperature in Celsius.</param>
/// <param name="Moisture">Moisture level (0-1).</param>
/// <param name="Pressure">Atmospheric pressure in hPa.</param>
public readonly record struct ClimateCell(float Temperature, float Moisture, float Pressure);

/// <summary>
/// River segment data for hydrology simulation.
/// </summary>
/// <param name="UpstreamId">Identifier of the upstream segment, or null for source.</param>
/// <param name="FlowRate">Water flow rate in cubic meters per second.</param>
public readonly record struct RiverSegment(string? UpstreamId, float FlowRate);

/// <summary>
/// Reference to a GPU buffer for compute operations.
/// </summary>
/// <param name="BufferId">GPU buffer identifier.</param>
/// <param name="Offset">Offset within the buffer.</param>
/// <param name="Size">Size of the data in bytes.</param>
public readonly record struct GpuBufferRef(int BufferId, int Offset, int Size);

/// <summary>
/// Terrain data for a region or cell.
/// </summary>
/// <param name="Elevation">Elevation in meters.</param>
/// <param name="Slope">Slope angle in degrees.</param>
/// <param name="Roughness">Surface roughness factor (0-1).</param>
public readonly record struct TerrainData(float Elevation, float Slope, float Roughness);

/// <summary>
/// Vegetation data for a region or cell.
/// </summary>
/// <param name="Density">Vegetation density (0-1).</param>
/// <param name="Type">Vegetation type classification.</param>
public readonly record struct VegetationData(float Density, string Type);
