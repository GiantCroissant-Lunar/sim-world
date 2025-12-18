using System.Text.Json;
using Microsoft.Extensions.Logging;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Ecs;
using SimWorld.Geology.Abstractions;

namespace SimWorld.Ecs.Worlds;

/// <summary>
/// Physical World implementation for terrain, climate, and hydrology simulation.
/// </summary>
/// <remarks>
/// Per RFC-012 §3.1.1, this world handles:
/// - Tectonics and plate movement
/// - Erosion
/// - Climate fields
/// - Hydrology
/// - Vegetation grids
///
/// Operates at high frequency with potential GPU acceleration.
/// </remarks>
public sealed class PhysicalWorld : SimWorldBase, IPhysicalWorld
{
    private readonly ILogger<PhysicalWorld>? _logger;
    private readonly TerrainConfig? _terrainConfig;
    private readonly string _worldId;

    /// <summary>
    /// Domain name constant for the Physical World.
    /// </summary>
    public const string Domain = "Physical";

    /// <summary>
    /// Initializes a new instance of the <see cref="PhysicalWorld"/> class.
    /// </summary>
    /// <param name="worldId">The world identifier.</param>
    /// <param name="terrainConfig">Optional terrain configuration.</param>
    /// <param name="logger">Optional logger.</param>
    public PhysicalWorld(
        string worldId,
        TerrainConfig? terrainConfig = null,
        ILogger<PhysicalWorld>? logger = null)
        : base(Domain)
    {
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
        _terrainConfig = terrainConfig;
        _logger = logger;
    }

    /// <inheritdoc />
    public int EpochsPerCycle { get; set; } = 10;

    /// <inheritdoc />
    public override Task<IReadOnlyList<WorldEvent>> StepAsync(CancellationToken ct = default)
    {
        ThrowIfDisposed();

        if (!IsEnabled)
        {
            return Task.FromResult<IReadOnlyList<WorldEvent>>(Array.Empty<WorldEvent>());
        }

        var events = new List<WorldEvent>();

        // Increment world tick
        CurrentTick++;

        // TODO: Run physical systems (tectonics, erosion, climate, hydrology)
        // For now, emit a summary event if significant changes occurred

        _logger?.LogDebug("Physical world stepped to tick {Tick}", CurrentTick);

        return Task.FromResult<IReadOnlyList<WorldEvent>>(events);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<WorldEvent>> InitializeHeightfieldAsync(CancellationToken ct = default)
    {
        ThrowIfDisposed();

        var events = new List<WorldEvent>();

        if (_terrainConfig == null)
        {
            _logger?.LogDebug("No terrain config provided, skipping heightfield initialization");
            return Task.FromResult<IReadOnlyList<WorldEvent>>(events);
        }

        // Emit initialization event based on terrain source
        var eventId = Guid.NewGuid().ToString("N");
        var payload = new
        {
            sourceKind = _terrainConfig.TerrainSource.ToString(),
            externalSourceId = _terrainConfig.ExternalSourceId,
            externalSourceVersion = _terrainConfig.ExternalSourceVersion,
            extrapolationMode = _terrainConfig.ExtrapolationMode.ToString()
        };

        var initEvent = new WorldEvent
        {
            Id = eventId,
            WorldId = _worldId,
            SchemaVersion = 1,
            Tick = 0,
            RecordedAt = DateTimeOffset.UtcNow,
            EventType = _terrainConfig.TerrainSource == TerrainSourceKind.ProceduralTectonics
                ? "ProceduralHeightfieldInitialized"
                : "ExternalHeightfieldImported",
            DomainLayer = DomainName,
            EntityType = "Heightfield",
            EntityId = "heightfield-0",
            Payload = JsonDocument.Parse(JsonSerializer.Serialize(payload)),
            PreviousHash = null,
            Hash = "" // Will be computed by event store
        };

        events.Add(initEvent);

        _logger?.LogInformation("Initialized heightfield from {TerrainSource}", _terrainConfig.TerrainSource);

        return Task.FromResult<IReadOnlyList<WorldEvent>>(events);
    }
}
