using Microsoft.Extensions.DependencyInjection;
using SimWorld.Language.Abstractions;
using SimWorld.Language.Ecs.Systems;

namespace SimWorld.Language.Ecs;

/// <summary>
/// Extension methods for registering language ECS services.
/// </summary>
public static class LanguageEcsServiceCollectionExtensions
{
    /// <summary>
    /// Registers the <see cref="ILanguageSystem"/> implementation.
    /// </summary>
    public static IServiceCollection AddLanguageEcsSystem(this IServiceCollection services)
    {
        services.AddSingleton<ILanguageSystem, LanguageSystem>();
        return services;
    }
}
