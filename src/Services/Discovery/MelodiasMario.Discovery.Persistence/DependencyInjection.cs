using MelodiasMario.Discovery.Core.Favorites;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Persistence.Database;
using MelodiasMario.Discovery.Persistence.Favorites;
using MelodiasMario.Discovery.Persistence.Search;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace MelodiasMario.Discovery.Persistence;

/// <summary>Composes Discovery storage without opening connections or applying migrations.</summary>
public static class DependencyInjection
{
    private const string DatabaseName = "discovery_db";
    private const string RuntimeRole = "discovery_runtime";
    private const string SearchPath = "pg_catalog,public";

    /// <summary>Validates the runtime identity and resolves the operation origin separately for each write.</summary>
    public static void AddDiscoveryStorage(
        this IServiceCollection services,
        string? connectionString,
        Func<IServiceProvider, string?> currentOperation
    )
    {
        var database = new NpgsqlConnectionStringBuilder(connectionString);

        if (database.Database != DatabaseName || database.Username != RuntimeRole)
        {
            throw new InvalidOperationException("Discovery storage requires discovery_runtime on discovery_db.");
        }

        database.SearchPath = SearchPath;
        services.AddDbContextFactory<DiscoveryDbContext>(options => options.UseNpgsql(database.ConnectionString));
        services.AddSingleton<DiscoveryStoreStatus>();
        services.AddSingleton<ISearchSettingsRepository, SearchSettingsRepository>();
        services.AddSingleton<IFavoriteRevisionReader, FavoriteRevisionReader>();
        services.AddSingleton<IFavoriteRepository>(provider => new FavoriteRepository(
            provider.GetRequiredService<IDbContextFactory<DiscoveryDbContext>>(),
            () => currentOperation(provider)
        ));
    }
}
