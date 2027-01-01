using MelodiasMario.Playlists.Infrastructure;
using MelodiasMario.Playlists.Persistence.Database;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MelodiasMario.Playlists.Api;

/// <summary>Checks the owner database before probing the signed Identity path.</summary>
internal sealed class PlaylistReadiness(
    PlaylistStoreStatus playlistStoreStatus,
    IdentityPlaylistClient identityClient
) : IHealthCheck
{
    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (!await playlistStoreStatus.IsReadyAsync(cancellationToken))
        {
            return HealthCheckResult.Unhealthy("Playlist schema or runtime grants do not match.");
        }

        return await identityClient.IsReadyAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Identity is unready or rejected the Playlists probe.");
    }
}
