using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Persistence.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace MelodiasMario.Playlists.Persistence;

/// <summary>
/// Registers playlist persistence explicitly. No migration or database connection occurs at registration.
/// </summary>
public static class DependencyInjection
{
    private const string DatabaseName = "playlist_db";
    private const string RuntimeRole = "playlist_runtime";

    /// <summary>
    /// Registers playlist persistence explicitly. No migration or database connection occurs at registration.
    /// </summary>
    /// <param name="services">The service collection to add the playlist persistence services to.</param>
    /// <param name="connectionString">The connection string for the PostgreSQL database.</param>
    /// <returns>The updated service collection.</returns>
    /// <exception cref="InvalidOperationException">Thrown if the connection string does not specify the expected database and username.</exception>
    public static IServiceCollection AddPlaylistWriter(this IServiceCollection services, string? connectionString)
    {
        var settings = new NpgsqlConnectionStringBuilder(connectionString);

        if (settings.Database != DatabaseName || settings.Username != RuntimeRole)
        {
            throw new InvalidOperationException("Writes require playlist_runtime on playlist_db.");
        }

        // The factory also registers one scoped context shared by the guild transaction and its repositories.
        services.AddDbContextFactory<PlaylistDbContext>(options => options.UseNpgsql(settings.ConnectionString));
        services.AddScoped<GuildWriteTransaction>();
        services.AddScoped<IPlaylistCommandSettlement, PlaylistCommandSettlement>();
        services.AddScoped<PlaylistStore>();
        services.AddScoped<PlaylistStoreStatus>();
        services.AddScoped<IPlaylistEventReader, Messaging.PlaylistOutboxRepository>();
        services.AddScoped<PlaylistSnapshotReader>();
        services.AddScoped<IPlaylistSnapshotReader>(provider => provider.GetRequiredService<PlaylistSnapshotReader>());
        services.AddScoped<IPlaylistSnapshotRepository, PlaylistSnapshotRepository>();
        services.AddScoped<PlaylistRepository>();
        services.AddScoped<IPlaylistRepository>(provider => provider.GetRequiredService<PlaylistRepository>());
        services.AddScoped<IGuildPlaylistTracks>(provider => provider.GetRequiredService<PlaylistRepository>());
        return services.AddScoped<IPlaylistTrackRepository, PlaylistTrackRepository>();
    }
}
