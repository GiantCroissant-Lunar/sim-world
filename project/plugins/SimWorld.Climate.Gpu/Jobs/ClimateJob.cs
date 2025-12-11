using SimWorld.WebGpu;

namespace SimWorld.Climate.Gpu.Jobs;

/// <summary>
/// GPU job for climate simulation (RFC-013 §4.2.3).
/// Simulates temperature, moisture, and pressure propagation.
/// </summary>
public record ClimateJob : IGpuJob
{
    public string JobType => "Climate";

    public required int TemperatureBufferId { get; init; }
    public required int MoistureBufferId { get; init; }
    public required int PressureBufferId { get; init; }
    public required int HeightfieldBufferId { get; init; }

    public required uint GridWidth { get; init; }
    public required uint GridHeight { get; init; }
    public required float SolarConstant { get; init; }
    public required float AxialTilt { get; init; }
    public required float OrbitalPosition { get; init; }
    public required int SimulationSteps { get; init; }
    public required uint Seed { get; init; }

    public IReadOnlyDictionary<string, object> Parameters => new Dictionary<string, object>
    {
        ["grid_width"] = GridWidth,
        ["grid_height"] = GridHeight,
        ["solar_constant"] = SolarConstant,
        ["axial_tilt"] = AxialTilt,
        ["orbital_position"] = OrbitalPosition,
        ["simulation_steps"] = SimulationSteps,
        ["seed"] = Seed
    };

    public IReadOnlyList<BufferBinding> InputBuffers => new[]
    {
        new BufferBinding("heightfield", HeightfieldBufferId, 0, (int)(GridWidth * GridHeight * sizeof(float)), BufferUsage.StorageReadOnly)
    };

    public IReadOnlyList<BufferBinding> OutputBuffers => new[]
    {
        new BufferBinding("temperature", TemperatureBufferId, 0, (int)(GridWidth * GridHeight * sizeof(float)), BufferUsage.Storage),
        new BufferBinding("moisture", MoistureBufferId, 0, (int)(GridWidth * GridHeight * sizeof(float)), BufferUsage.Storage),
        new BufferBinding("pressure", PressureBufferId, 0, (int)(GridWidth * GridHeight * sizeof(float)), BufferUsage.Storage)
    };

    public (uint X, uint Y, uint Z) DispatchSize => (
        (GridWidth + 15) / 16,
        (GridHeight + 15) / 16,
        1
    );
}
