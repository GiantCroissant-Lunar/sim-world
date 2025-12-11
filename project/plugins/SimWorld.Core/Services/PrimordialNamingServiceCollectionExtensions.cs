using System;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions.Primordial;
using SimWorld.Core.Primordial;
using SimWorld.Text;
using SimWorld.Text.Tracery;

namespace SimWorld.Core.Services;

public static class PrimordialNamingServiceCollectionExtensions
{
    public static IServiceCollection AddPrimordialNamingServices(this IServiceCollection services)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        services.AddSingleton<IGrammarRegistry, GrammarRegistry>();
        services.AddSingleton<ITraceryEngine, TraceryEngine>();
        services.AddSingleton<INameComposer, PrimordialNameComposer>();
        services.AddSingleton<IPrimordialNameGenerator, PrimordialNameGenerator>();
        services.AddSingleton<IPrimordialTrueNameService, PrimordialTrueNameService>();
        services.AddSingleton<IPrimordialFieldNamingService, PrimordialNamingService>();
        services.AddSingleton<PrimordialWorldNamingService>();

        return services;
    }
}
