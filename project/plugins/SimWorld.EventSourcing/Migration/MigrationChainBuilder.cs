using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SimWorld.Core.Events.Migration;

namespace SimWorld.EventSourcing.Migration;

/// <summary>
/// Discovers and builds a <see cref="MigrationChain"/> by scanning assemblies for migrators.
/// </summary>
public sealed class MigrationChainBuilder
{
    /// <summary>
    /// Builds a migration chain by scanning the provided assemblies for <see cref="IEventMigrator"/> implementations.
    /// </summary>
    /// <param name="assemblies">Assemblies to scan for migrators.</param>
    /// <returns>A fully populated <see cref="MigrationChain"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="assemblies"/> is null.</exception>
    public MigrationChain Build(params Assembly[] assemblies)
    {
        if (assemblies is null)
        {
            throw new ArgumentNullException(nameof(assemblies));
        }

        var chain = new MigrationChain();

        foreach (var assembly in assemblies)
        {
            if (assembly is null)
            {
                continue;
            }

            var migratorTypes = GetMigratorTypes(assembly);

            foreach (var type in migratorTypes)
            {
                try
                {
                    var migrator = (IEventMigrator)Activator.CreateInstance(type)!;
                    chain.Register(migrator);
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException(
                        $"Failed to instantiate migrator {type.FullName}: {ex.Message}", ex);
                }
            }
        }

        return chain;
    }

    private static IEnumerable<Type> GetMigratorTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes()
                .Where(t => typeof(IEventMigrator).IsAssignableFrom(t)
                            && !t.IsAbstract
                            && !t.IsInterface
                            && t.GetConstructor(Type.EmptyTypes) != null);
        }
        catch (ReflectionTypeLoadException)
        {
            // Skip assemblies that can't be fully loaded
            return Enumerable.Empty<Type>();
        }
    }
}
