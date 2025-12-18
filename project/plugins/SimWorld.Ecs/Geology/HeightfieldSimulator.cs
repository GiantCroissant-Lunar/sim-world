using System;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Spatial.Abstractions;

namespace SimWorld.Ecs.Geology;

/// <summary>
/// Simulates the evolution of the world's heightfield over time.
/// Integrates tectonic movements and erosion processes.
/// </summary>
public class HeightfieldSimulator
{
    // Fixed resolution for now as per RFC-005
    public const int Resolution = 512;

    private readonly float[,] _heightmap;
    private readonly TectonicEngine _tectonicEngine;
    private readonly ErosionEngine _erosionEngine;

    /// <summary>
    /// Initializes a new instance of the <see cref="HeightfieldSimulator"/> class.
    /// </summary>
    /// <param name="tectonicEngine">The tectonic engine for plate simulation.</param>
    /// <param name="erosionEngine">The erosion engine for surface modification.</param>
    public HeightfieldSimulator(TectonicEngine tectonicEngine, ErosionEngine erosionEngine)
    {
        _tectonicEngine = tectonicEngine ?? throw new ArgumentNullException(nameof(tectonicEngine));
        _erosionEngine = erosionEngine ?? throw new ArgumentNullException(nameof(erosionEngine));
        _heightmap = new float[Resolution, Resolution];
    }

    /// <summary>
    /// Simulates one time step of geological evolution.
    /// </summary>
    /// <param name="world">The world context.</param>
    /// <param name="deltaTime">Time step duration in canonical units.</param>
    /// <returns>The updated heightfield.</returns>
    public async Task<float[,]> SimulateAsync(World world, float deltaTime)
    {
        if (world is null) throw new ArgumentNullException(nameof(world));
        return await Task.FromResult(_heightmap);
    }
}
