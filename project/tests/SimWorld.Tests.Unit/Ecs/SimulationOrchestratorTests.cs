using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions;
using SimWorld.Culture.Abstractions;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Abstractions.Models;
using SimWorld.Political;
using SimWorld.Settlement;
using SimWorld.Abstractions.Settlement;
using SimWorld.Ecs;
using SimWorld.Time;
using Xunit;

namespace SimWorld.Tests.Unit.Ecs;

public sealed class SimulationOrchestratorTests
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

    private sealed class TestClock : ICanonicalClock
    {
        public CanonicalTick CurrentTick { get; private set; } = new CanonicalTick(0);

        public EpochMarker CurrentEpoch { get; private set; } = new EpochMarker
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

    private sealed class NoOpCultureRepository : ICultureRepository
    {
        public Task<Culture?> GetAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<Culture?>(null);
        }

        public Task<IReadOnlyList<Culture>> GetByRegionAsync(string regionId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Culture> result = Array.Empty<Culture>();
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<Culture>> GetByLanguageAsync(string languageId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Culture> result = Array.Empty<Culture>();
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<Culture>> GetAncestryAsync(string cultureId, int maxDepth = 5, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Culture> result = Array.Empty<Culture>();
            return Task.FromResult(result);
        }

        public Task<Culture> CreateAsync(Culture culture, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(culture);
        }

        public Task UpdateAsync(Culture culture, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Culture>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Culture> result = Array.Empty<Culture>();
            return Task.FromResult(result);
        }
    }

    private sealed class NoOpStateRepository : IStateRepository
    {
        public Task<State?> GetAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<State?>(null);
        }

        public Task<IReadOnlyList<State>> GetByCultureAsync(string cultureId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<State> result = Array.Empty<State>();
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<State>> GetByRegionAsync(string regionId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<State> result = Array.Empty<State>();
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<State>> GetAlliesAsync(string stateId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<State> result = Array.Empty<State>();
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<State>> GetAtWarWithAsync(string stateId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<State> result = Array.Empty<State>();
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<State>> GetVassalsAsync(string stateId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<State> result = Array.Empty<State>();
            return Task.FromResult(result);
        }

        public Task<State> CreateAsync(State state, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(state);
        }

        public Task UpdateAsync(State state, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<State>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            IReadOnlyList<State> result = Array.Empty<State>();
            return Task.FromResult(result);
        }
    }

    private sealed class NoOpSettlementRepository : SimWorld.Settlement.ISettlementRepository
    {
        public Task<Settlement?> GetAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<Settlement?>(null);
        }

        public Task<IReadOnlyList<Settlement>> GetByRegionAsync(string regionId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Settlement> result = Array.Empty<Settlement>();
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<Settlement>> GetByCultureAsync(string cultureId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Settlement> result = Array.Empty<Settlement>();
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<Settlement>> GetByStateAsync(string stateId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Settlement> result = Array.Empty<Settlement>();
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<Settlement>> GetCapitalsAsync(CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Settlement> result = Array.Empty<Settlement>();
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<Settlement>> GetByMinPopulationAsync(long minPopulation, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Settlement> result = Array.Empty<Settlement>();
            return Task.FromResult(result);
        }

        public Task<Settlement> CreateAsync(Settlement settlement, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(settlement);
        }

        public Task UpdateAsync(Settlement settlement, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Settlement>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Settlement> result = Array.Empty<Settlement>();
            return Task.FromResult(result);
        }
    }

    private sealed class NoOpLanguageRepository : ILanguageRepository
    {
        public Task<LanguageModel?> GetAsync(string id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<LanguageModel?>(null);
        }

        public Task<IReadOnlyList<LanguageModel>> GetByFamilyAsync(string family, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<LanguageModel> result = Array.Empty<LanguageModel>();
            return Task.FromResult(result);
        }

        public Task<LanguageModel> CreateAsync(LanguageModel language, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(language);
        }

        public Task UpdateAsync(LanguageModel language, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task InitializeAsync_registers_all_rfc006_systems()
    {
        using var world = SimulationWorld.Create();

        var services = new ServiceCollection();
        services.AddSingleton<IEventStore, NoOpEventStore>();
        services.AddSingleton<ICanonicalClock, TestClock>();
        services.AddSingleton<ICultureRepository, NoOpCultureRepository>();
        services.AddSingleton<ILanguageRepository, NoOpLanguageRepository>();
        services.AddSingleton<IStateRepository, NoOpStateRepository>();
        services.AddSingleton<ISettlementRepository, NoOpSettlementRepository>();
        services.AddSingleton("world_test");
        services.AddSingleton(world);
        services.AddPoliticalServices();
        services.AddRfc006Services();

        var provider = services.BuildServiceProvider();
        var scheduler = new SystemScheduler();
        var clock = provider.GetRequiredService<ICanonicalClock>();
        var eventStore = provider.GetRequiredService<IEventStore>();
        var orchestrator = new SimulationOrchestrator(
            scheduler,
            provider,
            "world_test",
            clock,
            eventStore);

        await orchestrator.InitializeAsync();

        Assert.Equal(10, scheduler.Systems.Count);
    }

    [Fact]
    public async Task RunSimulationPhaseAsync_advances_clock_for_each_tick()
    {
        using var world = SimulationWorld.Create();

        var services = new ServiceCollection();
        services.AddSingleton<IEventStore, NoOpEventStore>();
        services.AddSingleton<ICanonicalClock, TestClock>();
        services.AddSingleton<ICultureRepository, NoOpCultureRepository>();
        services.AddSingleton<ILanguageRepository, NoOpLanguageRepository>();
        services.AddSingleton<IStateRepository, NoOpStateRepository>();
        services.AddSingleton<ISettlementRepository, NoOpSettlementRepository>();
        services.AddSingleton("world_test");
        services.AddSingleton(world);
        services.AddPoliticalServices();
        services.AddRfc006Services();

        var provider = services.BuildServiceProvider();
        var scheduler = new SystemScheduler();
        var clock = (TestClock)provider.GetRequiredService<ICanonicalClock>();
        var eventStore = provider.GetRequiredService<IEventStore>();
        var orchestrator = new SimulationOrchestrator(
            scheduler,
            provider,
            "world_test",
            clock,
            eventStore);

        await orchestrator.InitializeAsync();

        var initialTick = clock.CurrentTick.Value;

        await orchestrator.RunSimulationPhaseAsync(SimulationPhase.Cultural, 3);

        Assert.Equal(initialTick + 3, clock.CurrentTick.Value);
    }
}
