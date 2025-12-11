using System.Threading.Tasks;

namespace SimWorld.Geology.Ecs.Geology;

/// <summary>
/// Simulates erosion and sedimentation processes.
/// </summary>
public class ErosionEngine
{
    /// <summary>
    /// Applies erosion processes to the heightmap.
    /// </summary>
    public Task ApplyErosionAsync(float[,] heightmap, float deltaTime)
    {
        return Task.CompletedTask;
    }
}
