using LiteDB;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SimWorld.Abstractions;
using SimWorld.Language.Abstractions;
using SimWorld.Storage.Documents.LiteDB;
using SimWorld.Storage.Documents.LiteDB.Repositories;

namespace Microsoft.Extensions.DependencyInjection;

public static class LiteDbRepositoryServiceCollectionExtensions
{
    public static IServiceCollection AddSimWorldLiteDbRepositories(
        this IServiceCollection services,
        Action<LiteDbDocumentStoreOptions>? configure = null)
    {
        if (services is null) throw new ArgumentNullException(nameof(services));

        var options = new LiteDbDocumentStoreOptions();
        configure?.Invoke(options);

        services.TryAddSingleton(options);

        services.TryAddSingleton<ILiteDatabase>(_ =>
        {
            var connectionString = string.IsNullOrWhiteSpace(options.ConnectionString)
                ? "Filename=simworld-documents.db;Connection=shared"
                : options.ConnectionString;

            return new LiteDatabase(connectionString);
        });

        services.TryAddSingleton<WorldDocumentRepositoryLiteDb>();
        services.AddScoped<IWorldRepository, LiteDbWorldRepository>();

        services.TryAddSingleton<LanguageDocumentRepositoryLiteDb>();
        services.AddScoped<ILanguageRepository, LiteDbLanguageRepository>();

        services.TryAddSingleton<LexemeDocumentRepositoryLiteDb>();
        services.AddScoped<ILexemeRepository, LiteDbLexemeRepository>();

        services.TryAddSingleton<OrthFormDocumentRepositoryLiteDb>();
        services.AddScoped<IOrthFormRepository, LiteDbOrthFormRepository>();

        services.TryAddSingleton<GlyphDocumentRepositoryLiteDb>();
        services.AddScoped<IGlyphRepository, LiteDbGlyphRepository>();

        return services;
    }
}
