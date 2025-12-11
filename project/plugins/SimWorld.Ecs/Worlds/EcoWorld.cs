using System.Text.Json;
using Microsoft.Extensions.Logging;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Ecs;

namespace SimWorld.Ecs.Worlds;

/// <summary>
/// Ecological World implementation for population and ecosystem simulation.
/// </summary>
/// <remarks>
/// Per RFC-012 §3.1.2, this world handles:
/// - Species populations per region
/// - Carrying capacity calculations
/// - Migration between regions
/// - Food web interactions
/// - Extinction checks
/// - Speciation trigger detection
///
/// Operates at medium frequency (1 eco-step per N physical epochs).
/// </remarks>
public sealed class EcoWorld : SimWorldBase, IEcoWorld
{
    private readonly ILogger<EcoWorld>? _logger;
    private readonly IClimateView? _climateView;
    private readonly IRegionTopologyView? _regionView;
    private readonly IHydrologyView? _hydrologyView;
    private readonly string _worldId;
    private readonly System.Collections.Generic.HashSet<string> _floodStressedRegions = new(System.StringComparer.Ordinal);

    /// <summary>
    /// Domain name constant for the Eco World.
    /// </summary>
    public const string Domain = "Eco";

    /// <summary>
    /// Initializes a new instance of the <see cref="EcoWorld"/> class.
    /// </summary>
    /// <param name="worldId">The world identifier.</param>
    /// <param name="climateView">Optional climate view for niche evaluation.</param>
    /// <param name="regionView">Optional region topology view.</param>
    /// <param name="logger">Optional logger.</param>
    /// <param name="hydrologyView">Optional hydrology view for flood risk evaluation.</param>
    public EcoWorld(
        string worldId,
        IClimateView? climateView = null,
        IRegionTopologyView? regionView = null,
        ILogger<EcoWorld>? logger = null,
        IHydrologyView? hydrologyView = null)
        : base(Domain)
    {
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
        _climateView = climateView;
        _regionView = regionView;
        _logger = logger;
        _hydrologyView = hydrologyView;
    }

    /// <inheritdoc />
    public int TicksPerCycle { get; set; } = 1;

    /// <inheritdoc />
    public override void Reset()
    {
        base.Reset();
        _floodStressedRegions.Clear();
    }

    /// <inheritdoc />
    public override async Task<IReadOnlyList<WorldEvent>> StepAsync(CancellationToken ct = default)
    {
        ThrowIfDisposed();

        if (!IsEnabled)
        {
            return Array.Empty<WorldEvent>();
        }

        var events = new List<WorldEvent>();

        // Increment world tick
        CurrentTick++;

        // TODO: Run ecological systems:
        // 1. Population growth with carrying capacity
        // 2. Migration based on resource availability
        // 3. Food web interactions
        // 4. Extinction checks
        // 5. Speciation trigger detection

        if (_hydrologyView is not null)
        {
            const int frequentFloodThreshold = 2;

            var floodProneRegions = await _hydrologyView
                .GetRegionsWithFrequentMegaFloodingAsync(CurrentTick, frequentFloodThreshold, ct)
                .ConfigureAwait(false);

            if (floodProneRegions.Count > 0)
            {
                _logger?.LogDebug(
                    "At tick {Tick}, {Count} regions have frequent megaflooding.",
                    CurrentTick,
                    floodProneRegions.Count);

                foreach (var regionId in floodProneRegions)
                {
                    if (!_floodStressedRegions.Add(regionId))
                    {
                        continue;
                    }

                    var hydrologyState = await _hydrologyView
                        .GetHydrologyForRegionAsync(regionId, CurrentTick, ct)
                        .ConfigureAwait(false);

                    var payload = new
                    {
                        regionId,
                        megaFloodCount = hydrologyState?.MegaFloodCount ?? 0,
                        lastMegaFloodTick = hydrologyState?.LastMegaFloodTick,
                        maxMegaFloodPeakDischarge = hydrologyState?.MaxMegaFloodPeakDischarge,
                        threshold = frequentFloodThreshold,
                        reason = "FrequentMegaFlooding"
                    };

                    var payloadDoc = JsonSerializer.SerializeToDocument(payload);

                    var ecoEvent = new WorldEvent
                    {
                        Id = Guid.NewGuid().ToString("N"),
                        WorldId = _worldId,
                        SchemaVersion = 1,
                        Tick = CurrentTick,
                        RecordedAt = DateTimeOffset.UtcNow,
                        EventType = "HabitatFloodStress",
                        DomainLayer = "Species",
                        EntityType = "Region",
                        EntityId = regionId,
                        Payload = payloadDoc,
                        PreviousHash = null,
                        Hash = string.Empty,
                        CausalEventId = null,
                        CausalChainId = null,
                        Description = $"Region '{regionId}' has frequent megaflooding (count >= {frequentFloodThreshold}).",
                        SignificanceScore = 7
                    };

                    events.Add(ecoEvent);
                }
            }
        }

        _logger?.LogDebug("Eco world stepped to tick {Tick}", CurrentTick);

        return events;
    }
}
