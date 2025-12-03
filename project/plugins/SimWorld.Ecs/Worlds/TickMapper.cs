using SimWorld.Abstractions.Ecs;

namespace SimWorld.Ecs.Worlds;

/// <summary>
/// Maps between world-local ticks and global canonical ticks.
/// </summary>
/// <remarks>
/// Per RFC-012 §3.3, each world has its own time scale mapped to a global tick.
/// Default ratios:
/// - Physical: 10x (10 world ticks per global tick)
/// - Eco: 1x (1 world tick per global tick)
/// - SocioCultural: 0.1x (1 world tick per 10 global ticks)
/// </remarks>
public sealed class TickMapper : ITickMapper
{
    private readonly Dictionary<string, double> _tickRatios;

    /// <summary>
    /// Initializes a new instance of the <see cref="TickMapper"/> class
    /// with default tick ratios.
    /// </summary>
    public TickMapper()
    {
        _tickRatios = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
        {
            [PhysicalWorld.Domain] = 10.0,
            [EcoWorld.Domain] = 1.0,
            [SocioCulturalWorld.Domain] = 0.1
        };
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="TickMapper"/> class
    /// with specified tick ratios.
    /// </summary>
    /// <param name="physicalRatio">Physical world tick ratio.</param>
    /// <param name="ecoRatio">Eco world tick ratio.</param>
    /// <param name="socioCulturalRatio">Socio-cultural world tick ratio.</param>
    public TickMapper(double physicalRatio, double ecoRatio, double socioCulturalRatio)
    {
        if (physicalRatio <= 0) throw new ArgumentOutOfRangeException(nameof(physicalRatio));
        if (ecoRatio <= 0) throw new ArgumentOutOfRangeException(nameof(ecoRatio));
        if (socioCulturalRatio <= 0) throw new ArgumentOutOfRangeException(nameof(socioCulturalRatio));

        _tickRatios = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
        {
            [PhysicalWorld.Domain] = physicalRatio,
            [EcoWorld.Domain] = ecoRatio,
            [SocioCulturalWorld.Domain] = socioCulturalRatio
        };
    }

    /// <inheritdoc />
    public long ToGlobalTick(string domainName, long worldTick)
    {
        var ratio = GetTickRatio(domainName);
        return (long)(worldTick / ratio);
    }

    /// <inheritdoc />
    public long ToWorldTick(string domainName, long globalTick)
    {
        var ratio = GetTickRatio(domainName);
        return (long)(globalTick * ratio);
    }

    /// <inheritdoc />
    public double GetTickRatio(string domainName)
    {
        if (_tickRatios.TryGetValue(domainName, out var ratio))
        {
            return ratio;
        }

        // Default to 1:1 for unknown domains
        return 1.0;
    }

    /// <inheritdoc />
    public void SetTickRatio(string domainName, double ratio)
    {
        if (ratio <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ratio), "Tick ratio must be positive.");
        }

        _tickRatios[domainName] = ratio;
    }
}
