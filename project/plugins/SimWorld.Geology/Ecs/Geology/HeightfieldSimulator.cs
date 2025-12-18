using System;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Geology.Abstractions;
using SimWorld.Spatial.Abstractions;

namespace SimWorld.Geology.Ecs.Geology;

/// <summary>
/// Simulates the evolution of the world's heightfield over time.
/// Integrates tectonic movements, erosion processes, and keyframe anchoring (RFC-015).
/// </summary>
public class HeightfieldSimulator
{
    // Fixed resolution for now as per RFC-005
    public const int Resolution = 512;

    private readonly float[,] _heightmap;
    private readonly TectonicEngine _tectonicEngine;
    private readonly ErosionEngine _erosionEngine;
    private readonly ITerrainKeyframeService _keyframeService;
    private readonly IHeightfieldKeyframeStore _keyframeStore;

    /// <summary>
    /// Initializes a new instance of the <see cref="HeightfieldSimulator"/> class.
    /// </summary>
    public HeightfieldSimulator(
        TectonicEngine tectonicEngine,
        ErosionEngine erosionEngine,
        ITerrainKeyframeService keyframeService,
        IHeightfieldKeyframeStore keyframeStore)
    {
        _tectonicEngine = tectonicEngine ?? throw new ArgumentNullException(nameof(tectonicEngine));
        _erosionEngine = erosionEngine ?? throw new ArgumentNullException(nameof(erosionEngine));
        _keyframeService = keyframeService ?? throw new ArgumentNullException(nameof(keyframeService));
        _keyframeStore = keyframeStore ?? throw new ArgumentNullException(nameof(keyframeStore));
        _heightmap = new float[Resolution, Resolution];
    }

    /// <summary>
    /// Simulates one time step of geological evolution.
    /// </summary>
    public virtual async Task<float[,]> SimulateAsync(World world, float deltaTime)
    {
        if (world is null) throw new ArgumentNullException(nameof(world));

        // 1. Run Tectonics
        await _tectonicEngine.UpdateAsync(world, _heightmap, deltaTime);

        // 2. Run Erosion
        await _erosionEngine.ApplyErosionAsync(_heightmap, deltaTime);

        // 3. Apply Anchoring (RFC-015)
        await ApplyAnchoringAsync(world);

        return _heightmap;
    }

    private async Task ApplyAnchoringAsync(World world)
    {
        // Get active interval and anchoring config
        var (prev, next, fraction) = _keyframeService.GetActiveInterval(world.Id, world.CurrentTick);
        var config = _keyframeService.GetAnchoringConfig(world.Id, world.CurrentTick);

        // Optimization: If strength is 0, skip
        if (config.AnchorStrength <= 0.001f)
            return;

        float[]? prevData = null;
        float[]? nextData = null;

        // Load keyframe data if available
        if (prev is not null)
        {
            var buffer = await _keyframeStore.GetKeyframeBufferAsync(prev.Id);
            prevData = buffer.CpuData;
        }

        if (next is not null)
        {
            var buffer = await _keyframeStore.GetKeyframeBufferAsync(next.Id);
            nextData = buffer.CpuData;
        }

        // If we have neither, nothing to anchor to
        if (prevData is null && nextData is null)
            return;

        // Calculate target heightfield and apply anchoring
        // Note: This is the CPU implementation. In production, this would be an AnchoringJob on GPU.
        Parallel.For(0, Resolution, y =>
        {
            for (int x = 0; x < Resolution; x++)
            {
                int idx = y * Resolution + x;
                float currentH = _heightmap[x, y];

                // Compute target H based on interpolation
                float targetH = currentH;

                if (prevData is not null && nextData is not null)
                {
                    // Interpolate between prev and next
                    float h1 = prevData.Length > idx ? prevData[idx] : 0f;
                    float h2 = nextData.Length > idx ? nextData[idx] : 0f;
                    targetH = h1 + (h2 - h1) * fraction;
                }
                else if (prevData is not null)
                {
                    // Only prev available (e.g. after last keyframe with HoldLast)
                    targetH = prevData.Length > idx ? prevData[idx] : 0f;
                }
                else if (nextData is not null)
                {
                    // Only next available (e.g. before first keyframe)
                    targetH = nextData.Length > idx ? nextData[idx] : 0f;
                }

                // Apply anchoring logic: H_next = H_current + strength * clamp(H_target - H_current, -maxDrift, maxDrift)
                // RFC-015 §6.2
                float diff = targetH - currentH;
                float maxDrift = (float)config.MaxDriftClu; // Assuming heightmap is in CLU for this calc or scale handled elsewhere

                // Clamp difference
                if (maxDrift > 0)
                {
                    diff = Math.Clamp(diff, -maxDrift, maxDrift);
                }

                float anchoredH = currentH + (float)config.AnchorStrength * diff;

                // Bathymetry locking
                if (config.LockBathymetry)
                {
                    // If sign flips solely due to anchoring, revert to 0 (sea level) or keep original sign?
                    // RFC says: "sign of elevation cannot flip solely due to anchoring"
                    bool wasLand = currentH >= 0;
                    bool isLand = anchoredH >= 0;

                    if (wasLand != isLand)
                    {
                        // Prevent flip by clamping to 0 (or epsilon)
                        anchoredH = wasLand ? 0.001f : -0.001f;
                    }
                }

                _heightmap[x, y] = anchoredH;
            }
        });
    }
}
