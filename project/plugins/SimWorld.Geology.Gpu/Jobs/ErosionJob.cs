using SimWorld.WebGpu;

namespace SimWorld.Geology.Gpu.Jobs;

/// <summary>
/// GPU job for hydraulic and thermal erosion simulation (RFC-013 §4.2.2).
/// </summary>
public record ErosionJob : IGpuJob
{
    public string JobType => "Erosion";

    public required int HeightfieldBufferId { get; init; }
    public required int WaterMapBufferId { get; init; }
    public required int SedimentMapBufferId { get; init; }

    public required uint GridWidth { get; init; }
    public required uint GridHeight { get; init; }
    public required int Iterations { get; init; }
    public required float RainRate { get; init; }
    public required float Evaporation { get; init; }
    public required float SedimentCapacity { get; init; }
    public required float ErosionSpeed { get; init; }
    public required float DepositSpeed { get; init; }
    public required float ThermalRate { get; init; }
    public required uint Seed { get; init; }

    public IReadOnlyDictionary<string, object> Parameters => new Dictionary<string, object>
    {
        ["grid_width"] = GridWidth,
        ["grid_height"] = GridHeight,
        ["iterations"] = Iterations,
        ["rain_rate"] = RainRate,
        ["evaporation"] = Evaporation,
        ["sediment_capacity"] = SedimentCapacity,
        ["erosion_speed"] = ErosionSpeed,
        ["deposit_speed"] = DepositSpeed,
        ["thermal_rate"] = ThermalRate,
        ["seed"] = Seed
    };

    public IReadOnlyList<BufferBinding> InputBuffers => Array.Empty<BufferBinding>();

    public IReadOnlyList<BufferBinding> OutputBuffers => new[]
    {
        new BufferBinding("heightfield", HeightfieldBufferId, 0, (int)(GridWidth * GridHeight * sizeof(float)), BufferUsage.Storage),
        new BufferBinding("water", WaterMapBufferId, 0, (int)(GridWidth * GridHeight * sizeof(float)), BufferUsage.Storage),
        new BufferBinding("sediment", SedimentMapBufferId, 0, (int)(GridWidth * GridHeight * sizeof(float)), BufferUsage.Storage)
    };

    public (uint X, uint Y, uint Z) DispatchSize => (
        (GridWidth + 15) / 16,
        (GridHeight + 15) / 16,
        1
    );
}
