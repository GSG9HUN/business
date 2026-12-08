using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Persistence.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace MelodiasMario.Playlists.Persistence;

public static class DependencyInjection
{
    /// <summary>Only the isolated rehearsal reader can be registered during the copy verification phase.</summary>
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
