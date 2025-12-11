using SimWorld.WebGpu;

namespace SimWorld.Geology.Gpu.Jobs;

/// <summary>
/// GPU job for tectonic plate simulation (RFC-013 §4.2.1).
/// Simulates plate movement, collision, and subduction.
/// </summary>
public record TectonicsJob : IGpuJob
{
    public string JobType => "Tectonics";

    public required int HeightfieldBufferId { get; init; }
    public required int PlateMapBufferId { get; init; }
    public required int PlateVelocitiesBufferId { get; init; }

    public required uint GridWidth { get; init; }
    public required uint GridHeight { get; init; }
    public required float DeltaTime { get; init; }
    public required float SubductionRate { get; init; }
    public required float CollisionUpliftRate { get; init; }
    public required uint Seed { get; init; }

    public IReadOnlyDictionary<string, object> Parameters => new Dictionary<string, object>
    {
        ["grid_width"] = GridWidth,
        ["grid_height"] = GridHeight,
        ["delta_time"] = DeltaTime,
        ["subduction_rate"] = SubductionRate,
        ["collision_uplift_rate"] = CollisionUpliftRate,
        ["seed"] = Seed
    };

    public IReadOnlyList<BufferBinding> InputBuffers => new[]
    {
        new BufferBinding("plate_map", PlateMapBufferId, 0, (int)(GridWidth * GridHeight * sizeof(uint)), BufferUsage.StorageReadOnly),
        new BufferBinding("plate_velocities", PlateVelocitiesBufferId, 0, 16 * 16 * sizeof(float) * 2, BufferUsage.StorageReadOnly) // max 16 plates, 2 floats per plate
    };

    public IReadOnlyList<BufferBinding> OutputBuffers => new[]
    {
        new BufferBinding("heightfield", HeightfieldBufferId, 0, (int)(GridWidth * GridHeight * sizeof(float)), BufferUsage.Storage)
    };

    public (uint X, uint Y, uint Z) DispatchSize => (
        (GridWidth + 15) / 16,
        (GridHeight + 15) / 16,
        1
    );
}
