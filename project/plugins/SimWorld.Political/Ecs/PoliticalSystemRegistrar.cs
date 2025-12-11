using System;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Ecs;
using SimWorld.Ecs.Systems.Political;

namespace SimWorld.Political;

/// <summary>
/// Registers political ECS systems into the scheduler for the Political simulation phase.
/// </summary>
public sealed class PoliticalSystemRegistrar : ISystemRegistrar
{
    public void RegisterSystems(SystemScheduler scheduler, IServiceProvider serviceProvider, string worldId)
    {
        if (scheduler is null) throw new ArgumentNullException(nameof(scheduler));
        if (serviceProvider is null) throw new ArgumentNullException(nameof(serviceProvider));

        var successionSystem = serviceProvider.GetRequiredService<SuccessionSystem>();
        scheduler.AddSystem(successionSystem, SimulationPhases.Political);

        var stateFormationSystem = serviceProvider.GetRequiredService<StateFormationSystem>();
        scheduler.AddSystem(stateFormationSystem, SimulationPhases.Political);

        var warSystem = serviceProvider.GetRequiredService<WarSystem>();
        scheduler.AddSystem(warSystem, SimulationPhases.Political);

        var treatySystem = serviceProvider.GetRequiredService<TreatySystem>();
        scheduler.AddSystem(treatySystem, SimulationPhases.Political);
    }
}
