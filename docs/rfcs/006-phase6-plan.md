# RFC-006 Phase 6: Simulation Integration Plan

## Overview

This document outlines the comprehensive plan for implementing Phase 6 of RFC-006 (Traceable Culture & Politics), focusing on simulation integration. Phase 6 involves wiring the RFC-006 systems into the simulation loop, configuring execution phases, implementing cross-system event subscriptions, and adding simulation time drivers.

## Current State Analysis

### Completed Components (Phases 1-5)

1. **Phase 1-2**: Schema design and event type registration ✅

   - All RFC-006 event types registered in world-event schema
   - Culture, Political, and Settlement entity schemas defined
   - Proper domain layer classification implemented

2. **Phase 3-4**: Event integration and graph modeling ✅

   - All event types properly registered in EventTypes.cs
   - Schema registry updated with RFC-006 event payload schemas
   - ArangoDB collections and edge relationships defined
   - Graph traversal patterns established

3. **Phase 5**: System implementation ✅
   - All 10 RFC-006 systems implemented and tested:
     - Culture: TraitSystem, ValueSystem, SplitSystem, MigrationSystem
     - Political: SuccessionSystem, StateFormationSystem, WarSystem, TreatySystem
     - Settlement: LifecycleSystem, PopulationDynamicsSystem
   - Comprehensive dependency injection setup
   - Service collection extensions for all domains

### Existing Infrastructure

The Sim-World ECS infrastructure provides robust patterns for system integration:

- **BaseSystem**: Abstract base class for all ECS systems
- **SystemScheduler**: Phase-aware system execution coordinator
- **SimulationWorld**: Arch ECS world wrapper with query capabilities
- **Service Collection Extensions**: Modular DI registration

## Phase 6 Architecture

### 1. Simulation Integration Architecture

```mermaid
classDiagram
    class SimulationOrchestrator {
        +RunSimulationLoop()
        +ConfigurePhaseExecution()
        +RegisterCrossSystemSubscriptions()
    }

    class SystemScheduler {
        +AddSystem(BaseSystem, string phase)
        +SetPhase(string phase)
        +RunCurrentPhaseAsync()
    }

    class RFC006Systems {
        +CultureTraitSystem
        +CultureValueSystem
        +CultureSplitSystem
        +MigrationSystem
        +SuccessionSystem
        +StateFormationSystem
        +WarSystem
        +TreatySystem
        +SettlementLifecycleSystem
        +PopulationDynamicsSystem
    }

    class EventBus {
        +Subscribe(string eventType, SystemDelegate handler)
        +Publish(WorldEvent event)
    }

    class TimeDriver {
        +AdvanceSimulationTime()
        +GetCurrentPhaseTicks()
        +HandlePhaseTransitions()
    }

    SimulationOrchestrator --> SystemScheduler : Configures
    SimulationOrchestrator --> RFC006Systems : Registers
    SimulationOrchestrator --> EventBus : Sets up subscriptions
    SimulationOrchestrator --> TimeDriver : Coordinates
    SystemScheduler --> RFC006Systems : Executes
    EventBus --> RFC006Systems : Notifies
    TimeDriver --> SystemScheduler : Triggers
```

### 2. Phase Configuration Strategy

**Simulation Phase Mapping:**

| Simulation Phase | RFC-006 Systems                                                             | Execution Order | Tick Frequency |
| ---------------- | --------------------------------------------------------------------------- | --------------- | -------------- |
| Geological       | None                                                                        | N/A             | N/A            |
| Biological       | None                                                                        | N/A             | N/A            |
| Cultural         | CultureTraitSystem, CultureValueSystem, CultureSplitSystem, MigrationSystem | 1-4             | Every 10 ticks |
| Political        | SuccessionSystem, StateFormationSystem, WarSystem, TreatySystem             | 5-8             | Every 5 ticks  |
| Historical       | SettlementLifecycleSystem, PopulationDynamicsSystem                         | 9-10            | Every tick     |

### 3. Cross-System Event Subscription Matrix

| Event Type        | Emitting System           | Subscribing Systems                      | Subscription Logic                                                |
| ----------------- | ------------------------- | ---------------------------------------- | ----------------------------------------------------------------- |
| TraitEvolution    | CultureTraitSystem        | StateFormationSystem, WarSystem          | Cultural traits affect state formation and war likelihood         |
| ValueShift        | CultureValueSystem        | SuccessionSystem, TreatySystem           | Value changes influence political stability and diplomacy         |
| CultureSplit      | CultureSplitSystem        | MigrationSystem, StateFormationSystem    | New cultures may migrate or form states                           |
| MigrationStart    | MigrationSystem           | WarSystem, TreatySystem                  | Population movements can trigger conflicts or alliances           |
| SuccessionCrisis  | SuccessionSystem          | WarSystem, StateFormationSystem          | Leadership disputes may lead to civil wars or state fragmentation |
| StateFormed       | StateFormationSystem      | WarSystem, TreatySystem                  | New states establish diplomatic relationships                     |
| WarDeclared       | WarSystem                 | MigrationSystem, TreatySystem            | Wars cause population movements and eventual peace treaties       |
| TreatySigned      | TreatySystem              | MigrationSystem, StateFormationSystem    | Alliances enable population exchanges and state mergers           |
| SettlementFounded | SettlementLifecycleSystem | CultureSplitSystem, StateFormationSystem | New settlements may spawn cultures or become capitals             |
| PopulationGrowth  | PopulationDynamicsSystem  | WarSystem, MigrationSystem               | Population pressure triggers expansion or conflict                |

## Implementation Plan

### Step 1: System Registration and Phase Configuration

**Objective**: Register all RFC-006 systems with the SystemScheduler and configure their phase associations.

**Implementation:**

```csharp
// In SimulationOrchestrator.cs or similar integration point
public void ConfigureRfc006Systems(
    SystemScheduler scheduler,
    IServiceProvider serviceProvider,
    string worldId)
{
    // Culture Systems (Cultural Phase)
    var cultureTraitSystem = serviceProvider.GetRequiredService<CultureTraitSystem>();
    scheduler.AddSystem(cultureTraitSystem, SimulationPhases.Cultural);

    var cultureValueSystem = serviceProvider.GetRequiredService<CultureValueSystem>();
    scheduler.AddSystem(cultureValueSystem, SimulationPhases.Cultural);

    var cultureSplitSystem = serviceProvider.GetRequiredService<CultureSplitSystem>();
    scheduler.AddSystem(cultureSplitSystem, SimulationPhases.Cultural);

    var migrationSystem = serviceProvider.GetRequiredService<MigrationSystem>();
    scheduler.AddSystem(migrationSystem, SimulationPhases.Cultural);

    // Political Systems (Political Phase)
    var successionSystem = serviceProvider.GetRequiredService<SuccessionSystem>();
    scheduler.AddSystem(successionSystem, SimulationPhases.Political);

    var stateFormationSystem = serviceProvider.GetRequiredService<StateFormationSystem>();
    scheduler.AddSystem(stateFormationSystem, SimulationPhases.Political);

    var warSystem = serviceProvider.GetRequiredService<WarSystem>();
    scheduler.AddSystem(warSystem, SimulationPhases.Political);

    var treatySystem = serviceProvider.GetRequiredService<TreatySystem>();
    scheduler.AddSystem(treatySystem, SimulationPhases.Political);

    // Settlement Systems (Historical Phase)
    var settlementLifecycleSystem = serviceProvider.GetRequiredService<SettlementLifecycleSystem>();
    scheduler.AddSystem(settlementLifecycleSystem, SimulationPhases.Historical);

    var populationDynamicsSystem = serviceProvider.GetRequiredService<PopulationDynamicsSystem>();
    scheduler.AddSystem(populationDynamicsSystem, SimulationPhases.Historical);
}
```

### Step 2: Cross-System Event Subscription Mechanism

**Objective**: Implement event-driven communication between RFC-006 systems using the existing event bus pattern.

**Implementation:**

```csharp
// EventSubscriptionManager.cs
public class Rfc006EventSubscriptionManager
{
    private readonly IEventStore _eventStore;
    private readonly IServiceProvider _serviceProvider;

    public Rfc006EventSubscriptionManager(
        IEventStore eventStore,
        IServiceProvider serviceProvider)
    {
        _eventStore = eventStore;
        _serviceProvider = serviceProvider;
    }

    public void SetupCrossSystemSubscriptions()
    {
        // Culture → Political subscriptions
        _eventStore.Subscribe("TraitEvolution", async (evt, ct) =>
        {
            var warSystem = _serviceProvider.GetRequiredService<WarSystem>();
            var stateFormationSystem = _serviceProvider.GetRequiredService<StateFormationSystem>();

            // Update war likelihood based on cultural trait changes
            await warSystem.HandleCulturalTraitChange(evt, ct);

            // Check if trait evolution should trigger state formation
            await stateFormationSystem.HandleCulturalDevelopment(evt, ct);
        });

        // Political → Settlement subscriptions
        _eventStore.Subscribe("WarDeclared", async (evt, ct) =>
        {
            var migrationSystem = _serviceProvider.GetRequiredService<MigrationSystem>();
            var populationSystem = _serviceProvider.GetRequiredService<PopulationDynamicsSystem>();

            // Handle war-induced migrations
            await migrationSystem.HandleWarMigration(evt, ct);

            // Process population changes due to war
            await populationSystem.HandleWarPopulationEffects(evt, ct);
        });

        // Settlement → Culture subscriptions
        _eventStore.Subscribe("SettlementFounded", async (evt, ct) =>
        {
            var cultureSplitSystem = _serviceProvider.GetRequiredService<CultureSplitSystem>();

            // Check if new settlement should spawn a new culture
            await cultureSplitSystem.HandleSettlementCultureDivergence(evt, ct);
        });
    }
}
```

### Step 3: Simulation Time Driver Integration

**Objective**: Integrate RFC-006 systems with the simulation time driver for proper tick-based execution.

**Implementation:**

```csharp
// SimulationTimeDriver.cs extension
public class Rfc006TimeDriver : ITimeDriverExtension
{
    private readonly SystemScheduler _scheduler;
    private readonly ICanonicalClock _clock;
    private readonly IServiceProvider _serviceProvider;

    public Rfc006TimeDriver(
        SystemScheduler scheduler,
        ICanonicalClock clock,
        IServiceProvider serviceProvider)
    {
        _scheduler = scheduler;
        _clock = clock;
        _serviceProvider = serviceProvider;
    }

    public async Task AdvancePhaseAsync(SimulationPhase phase, long ticks, CancellationToken ct)
    {
        // Set the current phase for system filtering
        _scheduler.SetPhase(phase.ToString());

        // Execute systems for the specified number of ticks
        for (var i = 0; i < ticks; i++)
        {
            ct.ThrowIfCancellationRequested();

            // Advance the canonical clock
            _clock.Advance();

            // Execute phase-appropriate systems
            await _scheduler.RunCurrentPhaseAsync(ct);

            // Handle phase-specific time logic
            await HandlePhaseSpecificTimeLogic(phase, ct);
        }
    }

    private async Task HandlePhaseSpecificTimeLogic(SimulationPhase phase, CancellationToken ct)
    {
        switch (phase)
        {
            case SimulationPhase.Cultural:
                await HandleCulturalPhaseTimeLogic(ct);
                break;

            case SimulationPhase.Political:
                await HandlePoliticalPhaseTimeLogic(ct);
                break;

            case SimulationPhase.Historical:
                await HandleHistoricalPhaseTimeLogic(ct);
                break;
        }
    }

    private async Task HandleCulturalPhaseTimeLogic(CancellationToken ct)
    {
        var migrationSystem = _serviceProvider.GetRequiredService<MigrationSystem>();
        await migrationSystem.ProcessOngoingMigrations(ct);

        var cultureTraitSystem = _serviceProvider.GetRequiredService<CultureTraitSystem>();
        await cultureTraitSystem.ProcessTraitEvolution(ct);
    }

    private async Task HandlePoliticalPhaseTimeLogic(CancellationToken ct)
    {
        var warSystem = _serviceProvider.GetRequiredService<WarSystem>();
        await warSystem.ProcessOngoingWars(ct);

        var treatySystem = _serviceProvider.GetRequiredService<TreatySystem>();
        await treatySystem.ProcessTreatyObligations(ct);
    }

    private async Task HandleHistoricalPhaseTimeLogic(CancellationToken ct)
    {
        var populationSystem = _serviceProvider.GetRequiredService<PopulationDynamicsSystem>();
        await populationSystem.ProcessPopulationGrowth(ct);

        var settlementSystem = _serviceProvider.GetRequiredService<SettlementLifecycleSystem>();
        await settlementSystem.ProcessSettlementDevelopment(ct);
    }
}
```

### Step 4: Dependency Injection Configuration

**Objective**: Extend existing DI setup to support simulation integration components.

**Implementation:**

```csharp
// Rfc006SimulationIntegrationExtensions.cs
public static class Rfc006SimulationIntegrationExtensions
{
    public static IServiceCollection AddRfc006SimulationIntegration(
        this IServiceCollection services)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        // Register simulation integration components
        services.AddSingleton<SystemScheduler>();
        services.AddSingleton<Rfc006EventSubscriptionManager>();
        services.AddSingleton<Rfc006TimeDriver>();

        // Register simulation orchestrator
        services.AddSingleton<SimulationOrchestrator>();

        // Add existing RFC-006 services
        services.AddRfc006Services();

        return services;
    }
}
```

### Step 5: Simulation Orchestrator Implementation

**Objective**: Create the main orchestrator that coordinates all RFC-006 simulation activities.

**Implementation:**

```csharp
// SimulationOrchestrator.cs
public sealed class SimulationOrchestrator
{
    private readonly SystemScheduler _scheduler;
    private readonly Rfc006EventSubscriptionManager _subscriptionManager;
    private readonly Rfc006TimeDriver _timeDriver;
    private readonly IServiceProvider _serviceProvider;
    private readonly string _worldId;

    public SimulationOrchestrator(
        SystemScheduler scheduler,
        Rfc006EventSubscriptionManager subscriptionManager,
        Rfc006TimeDriver timeDriver,
        IServiceProvider serviceProvider,
        string worldId)
    {
        _scheduler = scheduler;
        _subscriptionManager = subscriptionManager;
        _timeDriver = timeDriver;
        _serviceProvider = serviceProvider;
        _worldId = worldId;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        // Configure all RFC-006 systems
        ConfigureRfc006Systems(_scheduler, _serviceProvider, _worldId);

        // Set up cross-system event subscriptions
        _subscriptionManager.SetupCrossSystemSubscriptions();

        // Initialize systems with world context
        await InitializeSystemsAsync(ct);
    }

    public async Task RunSimulationPhaseAsync(
        SimulationPhase phase,
        long ticks,
        CancellationToken ct = default)
    {
        // Validate phase transition
        if (!CanTransitionToPhase(phase))
        {
            throw new InvalidOperationException(
                $"Cannot transition to {phase} from current phase");
        }

        // Execute the phase
        await _timeDriver.AdvancePhaseAsync(phase, ticks, ct);
    }

    public async Task RunFullSimulationCycleAsync(
        long culturalTicks,
        long politicalTicks,
        long historicalTicks,
        CancellationToken ct = default)
    {
        // Cultural phase
        await RunSimulationPhaseAsync(
            SimulationPhase.Cultural, culturalTicks, ct);

        // Political phase
        await RunSimulationPhaseAsync(
            SimulationPhase.Political, politicalTicks, ct);

        // Historical phase
        await RunSimulationPhaseAsync(
            SimulationPhase.Historical, historicalTicks, ct);
    }

    private bool CanTransitionToPhase(SimulationPhase targetPhase)
    {
        // Implement phase transition logic based on simulation rules
        // Generally: Geological → Biological → Cultural → Political → Historical
        return true; // Simplified for example
    }

    private async Task InitializeSystemsAsync(CancellationToken ct)
    {
        // Get all registered systems and initialize them with world context
        var systems = _scheduler.Systems;

        foreach (var system in systems)
        {
            if (system is IInitializableSystem initializable)
            {
                await initializable.InitializeAsync(_worldId, ct);
            }
        }
    }
}
```

## Testing Strategy

### 1. Unit Tests for Integration Components

```csharp
// SimulationOrchestratorTests.cs
public class SimulationOrchestratorTests
{
    [Fact]
    public async Task Initialize_ConfiguresAllSystems()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddRfc006SimulationIntegration();
        services.AddSingleton(new SimulationWorld());
        services.AddSingleton<IEventStore>(new MockEventStore());
        services.AddSingleton<ICanonicalClock>(new CanonicalClock());

        var serviceProvider = services.BuildServiceProvider();
        var orchestrator = serviceProvider.GetRequiredService<SimulationOrchestrator>();

        // Act
        await orchestrator.InitializeAsync();

        // Assert
        var scheduler = serviceProvider.GetRequiredService<SystemScheduler>();
        Assert.Equal(10, scheduler.Systems.Count); // All RFC-006 systems registered
    }

    [Fact]
    public async Task RunSimulationPhase_ExecutesCorrectSystems()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddRfc006SimulationIntegration();
        // ... setup mocks and dependencies

        var serviceProvider = services.BuildServiceProvider();
        var orchestrator = serviceProvider.GetRequiredService<SimulationOrchestrator>();

        await orchestrator.InitializeAsync();

        // Act
        await orchestrator.RunSimulationPhaseAsync(SimulationPhase.Cultural, 1);

        // Assert
        var cultureTraitSystem = serviceProvider.GetRequiredService<CultureTraitSystem>();
        // Verify culture systems were executed but not political systems
    }
}
```

### 2. Integration Tests for Cross-System Events

```csharp
// CrossSystemEventIntegrationTests.cs
public class CrossSystemEventIntegrationTests
{
    [Fact]
    public async Task TraitEvolution_TriggersWarSystemRecalculation()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddRfc006SimulationIntegration();
        // ... setup with real event store and systems

        var serviceProvider = services.BuildServiceProvider();
        var orchestrator = serviceProvider.GetRequiredService<SimulationOrchestrator>();
        var eventStore = serviceProvider.GetRequiredService<IEventStore>();

        await orchestrator.InitializeAsync();

        // Act - Emit a trait evolution event
        var traitEvent = CreateTestTraitEvolutionEvent();
        await eventStore.AppendEvent(traitEvent);

        // Assert - Verify WarSystem was notified and recalculated probabilities
        var warSystem = serviceProvider.GetRequiredService<WarSystem>();
        Assert.True(warSystem.WasNotifiedAboutTraitChange);
    }
}
```

## Documentation Requirements

### 1. Architecture Documentation

- **Simulation Integration Guide**: Detailed explanation of how RFC-006 systems integrate with the simulation loop
- **Phase Execution Patterns**: Documentation of phase-based execution strategies
- **Event Flow Diagrams**: Visual representation of cross-system event relationships

### 2. API Documentation

- **SimulationOrchestrator API**: Usage patterns and configuration options
- **Time Driver Integration**: How to configure tick-based execution
- **Event Subscription Patterns**: Best practices for cross-system communication

### 3. Usage Examples

```csharp
// Example: Running a complete simulation cycle
var services = new ServiceCollection();
services.AddRfc006SimulationIntegration();
// ... add other required services

var serviceProvider = services.BuildServiceProvider();
var orchestrator = serviceProvider.GetRequiredService<SimulationOrchestrator>();

// Initialize the simulation
await orchestrator.InitializeAsync();

// Run a complete cycle: 100 cultural ticks, 50 political ticks, 25 historical ticks
await orchestrator.RunFullSimulationCycleAsync(100, 50, 25);

// Or run individual phases
await orchestrator.RunSimulationPhaseAsync(SimulationPhase.Cultural, 50);
```

## Implementation Roadmap

```mermaid
gantt
    title RFC-006 Phase 6 Implementation Roadmap
    dateFormat  YYYY-MM-DD
    section Design & Architecture
    Simulation Integration Design    :crit, active, des1, 2025-12-03, 3d
    Phase Configuration Strategy      :active, des2, 2025-12-04, 2d
    Event Subscription Architecture   :active, des3, 2025-12-05, 2d
    section Core Implementation
    System Registration Components    :active, des4, 2025-12-06, 4d
    Time Driver Integration            :active, des5, 2025-12-08, 3d
    Cross-System Event Bus             :active, des6, 2025-12-09, 3d
    Simulation Orchestrator           :active, des7, 2025-12-10, 4d
    section Testing & Validation
    Unit Tests for Integration         :active, des8, 2025-12-12, 5d
    Integration Tests                 :active, des9, 2025-12-15, 5d
    End-to-End Simulation Tests        :active, des10, 2025-12-18, 4d
    section Documentation
    Architecture Documentation         :active, des11, 2025-12-20, 5d
    API Documentation                  :active, des12, 2025-12-22, 3d
    Usage Examples & Tutorials         :active, des13, 2025-12-23, 3d
```

## Success Criteria

### Phase 6 Completion Checklist

- [ ] All RFC-006 systems properly registered with SystemScheduler
- [ ] Phase-based execution configured and tested
- [ ] Cross-system event subscriptions implemented and validated
- [ ] Simulation time driver integrated with proper tick handling
- [ ] Dependency injection extensions for simulation components
- [ ] Comprehensive unit and integration tests passing
- [ ] Complete documentation for simulation integration patterns
- [ ] Performance benchmarks established for phase execution
- [ ] All existing tests continue to pass (no regressions)
- [ ] Simulation can run complete cycles without errors

## Next Steps

Upon completion of Phase 6, the following phases will be addressed:

### Phase 7: Advanced Features

- **Causality Engine Integration**: Deep causal relationships between cultural/political events
- **Graph Analytics**: Complex AQL queries for historical analysis
- **Performance Optimization**: Parallel execution strategies

### Phase 8: Production Readiness

- **Monitoring & Telemetry**: Simulation health and performance metrics
- **Error Recovery**: Robust failure handling and state recovery
- **Configuration Management**: Dynamic phase configuration and tuning

This comprehensive plan provides a complete blueprint for implementing Phase 6 of RFC-006, ensuring that all culture and politics systems are properly integrated into the Sim-World simulation infrastructure with proper phase management, event-driven communication, and time-based execution.
