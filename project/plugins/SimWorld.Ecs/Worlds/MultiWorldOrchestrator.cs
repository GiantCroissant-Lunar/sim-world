using System.Text.Json;
using Microsoft.Extensions.Logging;
using SimWorld.Abstractions;
using SimWorld.Abstractions.Causality;
using SimWorld.Abstractions.Ecs;
using SimWorld.Abstractions.Readers;
using SimWorld.Time;

namespace SimWorld.Ecs.Worlds;

/// <summary>
/// Orchestrates simulation phases across all ECS worlds.
/// </summary>
/// <remarks>
/// Per RFC-012 §4, the orchestrator:
/// 1. Steps Physical World (high frequency)
/// 2. Steps Eco World (medium frequency)
/// 3. Runs causality engine on events
/// 4. Steps Socio-Cultural World (low frequency)
/// 5. Commits all events to the store
/// </remarks>
public sealed class MultiWorldOrchestrator : IMultiWorldOrchestrator
{
    private readonly IWorldRegistry _worldRegistry;
    private readonly ITickMapper _tickMapper;
    private readonly IEventStore _eventStore;
    private readonly ICausalityEngine? _causalityEngine;
    private readonly IWorldStateReader? _worldStateReader;
    private readonly ICanonicalClock _clock;
    private readonly ILogger<MultiWorldOrchestrator>? _logger;
    private readonly string _worldId;

    private long _globalTick;

    /// <summary>
    /// Initializes a new instance of the <see cref="MultiWorldOrchestrator"/> class.
    /// </summary>
    public MultiWorldOrchestrator(
        IWorldRegistry worldRegistry,
        ITickMapper tickMapper,
        IEventStore eventStore,
        ICanonicalClock clock,
        string worldId,
        ICausalityEngine? causalityEngine = null,
        IWorldStateReader? worldStateReader = null,
        MultiWorldSimulationConfig? config = null,
        ILogger<MultiWorldOrchestrator>? logger = null)
    {
        _worldRegistry = worldRegistry ?? throw new ArgumentNullException(nameof(worldRegistry));
        _tickMapper = tickMapper ?? throw new ArgumentNullException(nameof(tickMapper));
        _eventStore = eventStore ?? throw new ArgumentNullException(nameof(eventStore));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _worldId = worldId ?? throw new ArgumentNullException(nameof(worldId));
        _causalityEngine = causalityEngine;
        _worldStateReader = worldStateReader;
        Config = config ?? new MultiWorldSimulationConfig();
        _logger = logger;
    }

    /// <inheritdoc />
    public long GlobalTick => _globalTick;

    /// <inheritdoc />
    public MultiWorldSimulationConfig Config { get; }

    /// <inheritdoc />
    public IWorldRegistry WorldRegistry => _worldRegistry;

    /// <inheritdoc />
    public ITickMapper TickMapper => _tickMapper;

    /// <inheritdoc />
    public async Task<IReadOnlyList<WorldEvent>> InitializeAsync(CancellationToken ct = default)
    {
        var events = new List<WorldEvent>();

        // Initialize Physical World heightfield
        var physicalEvents = await _worldRegistry.Physical.InitializeHeightfieldAsync(ct);
        events.AddRange(physicalEvents);

        // Persist initialization events
        if (events.Count > 0)
        {
            await PersistEventsAsync(events, ct);
        }

        _logger?.LogInformation("Multi-world orchestrator initialized with {EventCount} events", events.Count);

        return events;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WorldEvent>> RunCycleAsync(CancellationToken ct = default)
    {
        var allEvents = new List<WorldEvent>();

        // Phase 1: Physical World (high frequency)
        _logger?.LogDebug("Starting Physical phase at global tick {Tick}", _globalTick);
        for (var i = 0; i < Config.PhysicalTicksPerCycle; i++)
        {
            ct.ThrowIfCancellationRequested();
            var events = await _worldRegistry.Physical.StepAsync(ct);
            allEvents.AddRange(events);
        }

        // Persist Physical events
        if (allEvents.Count > 0)
        {
            await PersistEventsAsync(allEvents, ct);
        }

        // Phase 2: Eco World (medium frequency)
        _logger?.LogDebug("Starting Eco phase at global tick {Tick}", _globalTick);
        var ecoEvents = new List<WorldEvent>();
        for (var i = 0; i < Config.EcoTicksPerCycle; i++)
        {
            ct.ThrowIfCancellationRequested();
            var events = await _worldRegistry.Eco.StepAsync(ct);
            ecoEvents.AddRange(events);
        }
        allEvents.AddRange(ecoEvents);

        // Persist Eco events
        if (ecoEvents.Count > 0)
        {
            await PersistEventsAsync(ecoEvents, ct);
        }

        // Phase 3: Causality Processing
        if (Config.RunCausalityBetweenPhases && _causalityEngine != null && _worldStateReader != null)
        {
            _logger?.LogDebug("Running causality engine on {EventCount} events", allEvents.Count);
            var derivedEvents = await ProcessCausalityAsync(allEvents, ct);
            allEvents.AddRange(derivedEvents);

            if (derivedEvents.Count > 0)
            {
                await PersistEventsAsync(derivedEvents, ct);
            }
        }

        // Phase 4: Socio-Cultural World (low frequency)
        _logger?.LogDebug("Starting Socio-Cultural phase at global tick {Tick}", _globalTick);
        var socioEvents = new List<WorldEvent>();
        for (var i = 0; i < Config.SocioCulturalTicksPerCycle; i++)
        {
            ct.ThrowIfCancellationRequested();
            var events = await _worldRegistry.SocioCultural.StepAsync(ct);
            socioEvents.AddRange(events);
        }
        allEvents.AddRange(socioEvents);

        // Persist Socio-Cultural events
        if (socioEvents.Count > 0)
        {
            await PersistEventsAsync(socioEvents, ct);
        }

        // Advance global tick and clock
        _globalTick++;
        _clock.Advance();

        _logger?.LogDebug("Completed cycle at global tick {Tick} with {EventCount} events",
            _globalTick, allEvents.Count);

        return allEvents;
    }

    /// <inheritdoc />
    public async Task<SimulationResult> RunUntilAsync(
        Func<long, bool> stopCondition,
        long maxTicks,
        CancellationToken ct = default)
    {
        var allEvents = new List<WorldEvent>();
        var startTick = _globalTick;
        var stopReason = SimulationStopReason.MaxTicksReached;

        try
        {
            while (_globalTick - startTick < maxTicks)
            {
                ct.ThrowIfCancellationRequested();

                if (stopCondition(_globalTick))
                {
                    stopReason = SimulationStopReason.ConditionMet;
                    break;
                }

                var cycleEvents = await RunCycleAsync(ct);
                allEvents.AddRange(cycleEvents);
            }
        }
        catch (OperationCanceledException)
        {
            stopReason = SimulationStopReason.Cancelled;
        }
        catch (InvalidOperationException ex)
        {
            _logger?.LogError(ex, "Error during simulation run");
            stopReason = SimulationStopReason.Error;
        }
        catch (JsonException ex)
        {
            _logger?.LogError(ex, "Error during simulation run");
            stopReason = SimulationStopReason.Error;
        }
        catch (ArgumentException ex)
        {
            _logger?.LogError(ex, "Error during simulation run");
            stopReason = SimulationStopReason.Error;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error during simulation run");
            throw;
        }

        return new SimulationResult(allEvents, _globalTick, stopReason);
    }

    /// <inheritdoc />
    public void SetWorldEnabled(string domainName, bool enabled)
    {
        var world = _worldRegistry.GetWorld(domainName);
        if (world != null)
        {
            world.SetEnabled(enabled);
            _logger?.LogInformation("Set {Domain} world enabled={Enabled}", domainName, enabled);
        }
    }

    private async Task<IReadOnlyList<WorldEvent>> ProcessCausalityAsync(
        IReadOnlyList<WorldEvent> events,
        CancellationToken ct)
    {
        var derivedEvents = new List<WorldEvent>();

        foreach (var evt in events)
        {
            ct.ThrowIfCancellationRequested();

            var triggered = await _causalityEngine!.EvaluateAsync(evt, _worldStateReader!, ct);

            foreach (var trigger in triggered)
            {
                // Convert TriggeredEvent to WorldEvent
                var derivedEvent = new WorldEvent
                {
                    Id = Guid.NewGuid().ToString("N"),
                    WorldId = _worldId,
                    SchemaVersion = 1,
                    Tick = _globalTick,
                    RecordedAt = DateTimeOffset.UtcNow,
                    EventType = trigger.EventType,
                    DomainLayer = trigger.DomainLayer,
                    EntityType = trigger.EntityType,
                    EntityId = trigger.EntityId,
                    Payload = trigger.Payload,
                    PreviousHash = null, // Will be set by event store
                    Hash = "", // Will be computed by event store
                    CausalEventId = trigger.CausalEventId,
                    CausalChainId = trigger.CausalChainId
                };

                derivedEvents.Add(derivedEvent);
            }
        }

        return derivedEvents;
    }

    private async Task PersistEventsAsync(IReadOnlyList<WorldEvent> events, CancellationToken ct)
    {
        foreach (var evt in events)
        {
            ct.ThrowIfCancellationRequested();
            await _eventStore.AppendEvent(evt, ct);
        }
    }
}
