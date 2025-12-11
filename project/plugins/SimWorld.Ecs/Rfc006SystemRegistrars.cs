using System;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Ecs.Systems.Culture;
using SimWorld.Ecs.Systems.Settlement;

namespace SimWorld.Ecs;

public sealed class CultureSystemRegistrar : ISystemRegistrar
{
    public void RegisterSystems(SystemScheduler scheduler, IServiceProvider serviceProvider, string worldId)
    {
        if (scheduler is null) throw new ArgumentNullException(nameof(scheduler));
        if (serviceProvider is null) throw new ArgumentNullException(nameof(serviceProvider));

        var cultureTraitSystem = serviceProvider.GetRequiredService<CultureTraitSystem>();
        scheduler.AddSystem(cultureTraitSystem, SimulationPhases.Cultural);

        var cultureValueSystem = serviceProvider.GetRequiredService<CultureValueSystem>();
        scheduler.AddSystem(cultureValueSystem, SimulationPhases.Cultural);

        var cultureSplitSystem = serviceProvider.GetRequiredService<CultureSplitSystem>();
        scheduler.AddSystem(cultureSplitSystem, SimulationPhases.Cultural);

        var migrationSystem = serviceProvider.GetRequiredService<MigrationSystem>();
        scheduler.AddSystem(migrationSystem, SimulationPhases.Cultural);
    }
}

public sealed class SettlementSystemRegistrar : ISystemRegistrar
{
    public void RegisterSystems(SystemScheduler scheduler, IServiceProvider serviceProvider, string worldId)
    {
        if (scheduler is null) throw new ArgumentNullException(nameof(scheduler));
        if (serviceProvider is null) throw new ArgumentNullException(nameof(serviceProvider));

        var settlementLifecycleSystem = serviceProvider.GetRequiredService<SettlementLifecycleSystem>();
        scheduler.AddSystem(settlementLifecycleSystem, SimulationPhases.Historical);

        var populationDynamicsSystem = serviceProvider.GetRequiredService<PopulationDynamicsSystem>();
        scheduler.AddSystem(populationDynamicsSystem, SimulationPhases.Historical);
    }
}
