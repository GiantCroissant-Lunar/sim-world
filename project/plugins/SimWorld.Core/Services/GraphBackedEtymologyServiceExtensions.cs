using System;
using Microsoft.Extensions.DependencyInjection;
using SimWorld.Abstractions.Storage;
using SimWorld.Language.Abstractions;
using SimWorld.Core.Services;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods for registering the graph-backed etymology service.
/// </summary>
public static class GraphBackedEtymologyServiceExtensions
{
    /// <summary>
    /// Adds the <see cref="GraphBackedEtymologyService"/> as the implementation
    /// of <see cref="IEtymologyService"/>.
    /// </summary>
    /// <remarks>
    /// Requires both <see cref="IGraphStore"/> and <see cref="IDocumentStore"/>
    /// to be registered in the service collection.
    /// </remarks>
    public static IServiceCollection AddGraphBackedEtymologyService(this IServiceCollection services)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        services.AddSingleton<IEtymologyService, GraphBackedEtymologyService>();

        return services;
    }
}
