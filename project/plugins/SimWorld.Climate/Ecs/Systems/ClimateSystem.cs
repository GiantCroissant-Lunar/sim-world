using System;
using System.Text.Json;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Ecs;
using SimWorld.Abstractions.Events;
using SimWorld.Climate.Abstractions;
using SimWorld.Spatial.Abstractions;
using World = SimWorld.Abstractions.World;

namespace SimWorld.Climate.Ecs.Systems;

/// <summary>
/// ECS system responsible for climate simulation including temperature,
/// precipitation, and climate event emission.
/// </summary>
public class ClimateSystem : IClimateSystem
{
    private readonly IClimateView _climateView;
    private readonly IEventStore _eventStore;
    private readonly IRegionRepository _regionRepository;

    private long _lastClimateUpdateTick;
    private const long ClimateUpdateInterval = 10; // Update every 10 ticks (per EarthDefaults.ClimateDefaults)

    public ClimateSystem(
        IClimateView climateView,
        IEventStore eventStore,
        IRegionRepository regionRepository)
    {
        _climateView = climateView ?? throw new ArgumentNullException(nameof(climateView));
        _eventStore = eventStore ?? throw new ArgumentNullException(nameof(eventStore));
        _regionRepository = regionRepository ?? throw new ArgumentNullException(nameof(regionRepository));
    }

    public async Task UpdateAsync(World world, float deltaTime)
    {
        if (world is null) throw new ArgumentNullException(nameof(world));

        // Only update climate at configured intervals
        if (world.CurrentTick - _lastClimateUpdateTick < ClimateUpdateInterval)
        {
            return;
        }

        // 1. Update regional climate data
        await UpdateRegionalClimate(world);

        // 2. Detect and emit climate events
        await DetectAndEmitClimateEvents(world);

        _lastClimateUpdateTick = world.CurrentTick;
    }

    private async Task UpdateRegionalClimate(World world)
    {
        var regions = await _regionRepository.GetByWorldIdAsync(world.Id);

        foreach (var region in regions)
        {
            // Calculate climate based on latitude, elevation, and global patterns
            var climate = CalculateRegionalClimate(world, region);

            // Climate data is materialized through projectors, not stored directly
            // The ClimateView is updated via event projection
        }
    }

    private ClimateData CalculateRegionalClimate(World world, Region region)
    {
        // Use Site.Y as latitude proxy (assuming Y represents north-south position)
        // In a full implementation, this would use proper geographic coordinates
        var latitude = region.Site.Y;

        // Use Site.X as a proxy for elevation variation (simplified)
        // In a full implementation, this would query the heightfield
        var elevation = 0.0;

        // Base temperature decreases with latitude (roughly 0.6°C per degree)
        var baseTemp = EarthDefaults.ClimateDefaults.GlobalAvgTempC - Math.Abs(latitude) * 0.6;

        // Temperature decreases with elevation (roughly 6.5°C per 1000m = 6.5°C per CLU)
        var elevationEffect = elevation * 6.5;
        var temperature = baseTemp - elevationEffect;

        // Moisture based on latitude (higher at equator and mid-latitudes)
        var moisture = 0.5 + 0.3 * Math.Cos(Math.Abs(latitude) * Math.PI / 90);

        // Precipitation based on moisture and temperature
        var precipitation = moisture * 2000; // mm/year

        // Drought detection
        var isDrought = precipitation < EarthDefaults.ClimateDefaults.DesertRainfallThresholdMm;

        // Köppen classification (simplified)
        var koppenClass = ClassifyKoppen(temperature, precipitation, isDrought);

        return new ClimateData(
            region.Id.Value,
            world.CurrentTick,
            temperature,
            moisture,
            precipitation,
            isDrought,
            koppenClass);
    }

    private string ClassifyKoppen(double temperature, double precipitation, bool isDrought)
    {
        if (isDrought || precipitation < 250) return "BWh"; // Hot desert
        if (precipitation < 500) return "BSh"; // Hot steppe
        if (temperature > EarthDefaults.ClimateDefaults.TropicalTempThresholdC) return "Af"; // Tropical rainforest
        if (temperature > 10) return "Cfa"; // Humid subtropical
        if (temperature > 0) return "Dfb"; // Warm-summer humid continental
        return "ET"; // Tundra
    }

    private async Task DetectAndEmitClimateEvents(World world)
    {
        // Check for drought conditions
        var regionsInDrought = await _climateView.GetRegionsInDroughtAsync(world.CurrentTick);

        foreach (var regionId in regionsInDrought)
        {
            // Check if this is a new drought (not present in previous tick)
            var previousDrought = await _climateView.GetRegionsInDroughtAsync(world.CurrentTick - ClimateUpdateInterval);
            if (!previousDrought.Contains(regionId))
            {
                await EmitDesertificationEvent(world, regionId);
            }
        }

        // Check for ice age conditions (global temperature anomaly)
        await CheckIceAgeConditions(world);
    }

    private async Task EmitDesertificationEvent(World world, string regionId)
    {
        var payload = JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            regionId,
            previousClimate = "Humid",
            newClimate = "Arid",
            rainfallReduction = 50.0 // percentage
        }));

        var desertEvent = new WorldEvent
        {
            Id = Guid.NewGuid().ToString("N"),
            WorldId = world.Id,
            SchemaVersion = 1,
            Tick = world.CurrentTick,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = Rfc005EventTypes.ClimateEvents.Desertification,
            DomainLayer = "Climate",
            EntityType = "Region",
            EntityId = regionId,
            Payload = payload,
            PreviousHash = null, // Will be set by EventStore
            Hash = string.Empty, // Will be computed by EventStore
            Description = $"Region {regionId} has undergone desertification",
            SignificanceScore = 6
        };

        await _eventStore.AppendEvent(desertEvent);
    }

    private async Task CheckIceAgeConditions(World world)
    {
        // Simplified ice age detection based on global temperature anomaly
        // In a full implementation, this would query climate data across all regions
        // and calculate a global temperature anomaly

        // Placeholder - would need global temperature tracking
        await Task.CompletedTask;
    }
}
