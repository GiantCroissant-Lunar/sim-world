using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SimWorld.Abstractions;
using SimWorld.Ecs;
using SimWorld.Time;
using Xunit;

namespace SimWorld.Tests.Unit.Ecs;

public sealed class SystemSchedulerTests
{
    private sealed class NoOpEventStore : IEventStore
    {
        public Task<WorldEvent> AppendEvent(WorldEvent @event, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(@event);
        }

        public Task<WorldEvent?> GetLastEvent(string worldId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<WorldEvent?>(null);
        }

        public Task<IReadOnlyList<WorldEvent>> QueryEvents(EventQuery query, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<WorldEvent> result = Array.Empty<WorldEvent>();
            return Task.FromResult(result);
        }

        public Task<HashChainVerificationResult> VerifyIntegrity(string worldId, CancellationToken cancellationToken = default)
        {
            var result = new HashChainVerificationResult
            {
                WorldId = worldId,
                IsValid = true,
                EventsChecked = 0
            };

            return Task.FromResult(result);
        }
    }

    private sealed class NoOpClock : ICanonicalClock
    {
        public CanonicalTick CurrentTick { get; private set; } = new(0);

        public EpochMarker CurrentEpoch { get; private set; } = new()
        {
            Name = "Test",
            StartTick = new CanonicalTick(0),
            EndTickExclusive = null
        };

        public void Advance(long ticks = 1)
        {
            CurrentTick = CurrentTick + ticks;
        }
    }

    private sealed class RecordingSystem : BaseSystem
    {
        private readonly string _name;
        private readonly List<string> _log;

        public RecordingSystem(string name, SimulationWorld world, IEventStore eventStore, ICanonicalClock clock, List<string> log)
            : base(world, eventStore, clock)
        {
            _name = name;
            _log = log;
        }

        public override Task UpdateAsync(CancellationToken cancellationToken = default)
        {
            _log.Add(_name);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Systems_execute_in_registration_order()
    {
        using var world = SimulationWorld.Create();
        var store = new NoOpEventStore();
        var clock = new NoOpClock();
        var log = new List<string>();

        var scheduler = new SystemScheduler();

        var first = new RecordingSystem("first", world, store, clock, log);
        var second = new RecordingSystem("second", world, store, clock, log);

        scheduler.AddSystem(first, "simulation");
        scheduler.AddSystem(second, "simulation");

        await scheduler.RunAllAsync();

        Assert.Equal(new[] { "first", "second" }, log);
    }

    [Fact]
    public async Task Phase_transitions_filter_executed_systems()
    {
        using var world = SimulationWorld.Create();
        var store = new NoOpEventStore();
        var clock = new NoOpClock();
        var log = new List<string>();

        var scheduler = new SystemScheduler();

        var geological = new RecordingSystem("geological", world, store, clock, log);
        var biological = new RecordingSystem("biological", world, store, clock, log);

        scheduler.AddSystem(geological, "Geological");
        scheduler.AddSystem(biological, "Biological");

        scheduler.SetPhase("Geological");
        await scheduler.RunCurrentPhaseAsync();

        Assert.Equal(new[] { "geological" }, log);

        log.Clear();

        scheduler.SetPhase("Biological");
        await scheduler.RunCurrentPhaseAsync();

        Assert.Equal(new[] { "biological" }, log);
    }

    [Fact]
    public void AddSystem_throws_when_arguments_are_null()
    {
        var scheduler = new SystemScheduler();
        using var world = SimulationWorld.Create();
        var store = new NoOpEventStore();
        var clock = new NoOpClock();
        var system = new RecordingSystem("sys", world, store, clock, new List<string>());

        Assert.Throws<ArgumentNullException>(() => scheduler.AddSystem(null!, "phase"));
        Assert.Throws<ArgumentNullException>(() => scheduler.AddSystem(system, null!));
    }

    [Fact]
    public void SetPhase_throws_when_phase_is_null()
    {
        var scheduler = new SystemScheduler();

        Assert.Throws<ArgumentNullException>(() => scheduler.SetPhase(null!));
    }

    [Fact]
    public void Systems_property_returns_registered_systems_in_order()
    {
        using var world = SimulationWorld.Create();
        var store = new NoOpEventStore();
        var clock = new NoOpClock();

        var scheduler = new SystemScheduler();

        var first = new RecordingSystem("first", world, store, clock, new List<string>());
        var second = new RecordingSystem("second", world, store, clock, new List<string>());

        scheduler.AddSystem(first, "simulation");
        scheduler.AddSystem(second, "simulation");

        Assert.Equal(new[] { first, second }, scheduler.Systems);
    }

    [Fact]
    public async Task RunCurrentPhaseAsync_does_nothing_when_no_phase_is_set()
    {
        using var world = SimulationWorld.Create();
        var store = new NoOpEventStore();
        var clock = new NoOpClock();
        var log = new List<string>();

        var scheduler = new SystemScheduler();
        var system = new RecordingSystem("sys", world, store, clock, log);

        scheduler.AddSystem(system, "phase");

        await scheduler.RunCurrentPhaseAsync();

        Assert.Empty(log);
    }

    [Fact]
    public async Task RunAllAsync_honors_cancellation_token()
    {
        using var world = SimulationWorld.Create();
        var store = new NoOpEventStore();
        var clock = new NoOpClock();
        var log = new List<string>();

        var scheduler = new SystemScheduler();

        var first = new RecordingSystem("first", world, store, clock, log);
        var second = new RecordingSystem("second", world, store, clock, log);

        scheduler.AddSystem(first, "phase");
        scheduler.AddSystem(second, "phase");

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() => scheduler.RunAllAsync(cts.Token));
        Assert.Empty(log);
    }

    [Fact]
    public async Task RunCurrentPhaseAsync_honors_cancellation_token()
    {
        using var world = SimulationWorld.Create();
        var store = new NoOpEventStore();
        var clock = new NoOpClock();
        var log = new List<string>();

        var scheduler = new SystemScheduler();

        var first = new RecordingSystem("first", world, store, clock, log);
        var second = new RecordingSystem("second", world, store, clock, log);

        scheduler.AddSystem(first, "phase");
        scheduler.AddSystem(second, "phase");

        scheduler.SetPhase("phase");

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() => scheduler.RunCurrentPhaseAsync(cts.Token));
        Assert.Empty(log);
    }
}
