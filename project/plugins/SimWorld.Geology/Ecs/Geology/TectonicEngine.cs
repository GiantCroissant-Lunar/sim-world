using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Geology.Abstractions;
using GeologyPlate = SimWorld.Geology.Abstractions.Plate;

namespace SimWorld.Geology.Ecs.Geology;

/// <summary>
/// Simulates tectonic plate movements and interactions.
/// </summary>
public class TectonicEngine
{
    /// <summary>
    /// Updates the state of tectonic plates and modifies the heightmap based on interactions.
    /// </summary>
    public Task UpdateAsync(World world, float[,] heightmap, float deltaTime)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Detects collisions between plates.
    /// </summary>
    public IEnumerable<string> DetectCollisions(IReadOnlyList<GeologyPlate> plates)
    {
        return new List<string>();
    }
}
