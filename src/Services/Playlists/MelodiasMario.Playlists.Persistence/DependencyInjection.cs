using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Persistence.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace MelodiasMario.Playlists.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPlaylistWriter(this IServiceCollection services, string? connectionString)
    {
        var settings = new NpgsqlConnectionStringBuilder(connectionString);

        if (settings.Database != "playlist_db" || settings.Username != "playlist_runtime")
        {
            throw new InvalidOperationException("Writes require playlist_runtime on playlist_db.");
        }

        services.AddDbContext<PlaylistDbContext>(options => options.UseNpgsql(settings.ConnectionString));
        services.AddScoped<GuildWriteTransaction>();
        services.AddScoped<IPlaylistCommandSettlement, PlaylistCommandSettlement>();
        services.AddScoped<PlaylistStore>();
        services.AddScoped<PlaylistSnapshotReader>();
        services.AddScoped<IPlaylistSnapshotReader>(provider => provider.GetRequiredService<PlaylistSnapshotReader>());
        services.AddScoped<IPlaylistSnapshotRepository, PlaylistSnapshotRepository>();
        services.AddScoped<PlaylistRepository>();
        services.AddScoped<IPlaylistRepository>(provider => provider.GetRequiredService<PlaylistRepository>());
        services.AddScoped<IGuildPlaylistTracks>(provider => provider.GetRequiredService<PlaylistRepository>());
        return services.AddScoped<IPlaylistTrackRepository, PlaylistTrackRepository>();
    }

    /// <summary>Verification uses the separate read-only login.</summary>
    public static IServiceCollection AddPlaylistVerification(this IServiceCollection services, string? connectionString)
    {
        var settings = new NpgsqlConnectionStringBuilder(connectionString);

        if (settings.Database != "playlist_db" || settings.Username != "playlist_verifier")
        {
            throw new InvalidOperationException("Verification requires playlist_verifier on playlist_db.");
        }

        services.AddDbContext<PlaylistDbContext>(options => options.UseNpgsql(settings.ConnectionString));
        return services.AddScoped<IPlaylistSnapshotReader, PlaylistSnapshotReader>();
    }
}
