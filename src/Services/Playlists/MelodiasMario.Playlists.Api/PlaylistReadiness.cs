using System.Net;
using System.Net.Http.Headers;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.Playlists.Persistence.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MelodiasMario.Playlists.Api;

/// <summary>Exercise the runtime connection and the signed Identity path without mutating guild data.</summary>
internal sealed class PlaylistReadiness(PlaylistDbContext db, IHttpClientFactory clients, InternalClientSettings identity) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = """
            SELECT current_database() = 'playlist_db' AND current_user = 'playlist_runtime'
            AND (SELECT array_agg(version ORDER BY version) FROM playlist_schema_migrations) = ARRAY[1,2,3,4,5]
            AND has_table_privilege(current_user, 'playlist_event_heads', 'SELECT')
            AND has_table_privilege(current_user, 'playlist_outbox', 'SELECT')
            AND NOT has_table_privilege(current_user, 'playlist_outbox', 'INSERT,UPDATE,DELETE,TRUNCATE')
            AND NOT has_table_privilege(current_user, 'playlist_event_heads', 'INSERT,UPDATE,DELETE,TRUNCATE')
            AND EXISTS (SELECT FROM pg_trigger WHERE tgrelid = 'playlists'::regclass
                AND tgname = 'playlist_change' AND tgenabled IN ('O','A'))
            AND EXISTS (SELECT FROM pg_trigger WHERE tgrelid = 'playlist_tracks'::regclass
                AND tgname = 'playlist_track_change' AND tgenabled IN ('O','A'))
            AND NOT has_schema_privilege(current_user, 'public', 'CREATE')
            AND NOT has_table_privilege(current_user, 'playlist_schema_migrations', 'INSERT,UPDATE,DELETE,TRUNCATE')
            AND has_sequence_privilege(current_user, 'playlists_id_seq', 'USAGE')
            AND has_sequence_privilege(current_user, 'playlist_tracks_id_seq', 'USAGE')
            AND bool_and(has_table_privilege(current_user, name, 'SELECT')
            AND has_table_privilege(current_user, name, 'INSERT')
            AND NOT has_table_privilege(current_user, name, 'TRUNCATE')
            AND CASE WHEN name IN ('playlists','playlist_tracks')
                THEN has_table_privilege(current_user, name, 'UPDATE')
                AND has_table_privilege(current_user, name, 'DELETE')
                    ELSE NOT has_table_privilege(current_user, name, 'UPDATE,DELETE') END)
            FROM unnest(ARRAY['playlists','playlist_tracks','playlist_snapshot_receipts',
                'playlist_command_receipts','playlist_closed_commands']) AS required(name)
            """;

        if (await command.ExecuteScalarAsync(cancellationToken) is not true)
        {
            return HealthCheckResult.Unhealthy("Playlist schema or runtime grants do not match.");
        }

        await db.Database.CloseConnectionAsync();
        using var client = clients.CreateClient("playlist-identity");
        using var ready = await client.GetAsync(new Uri(identity.BaseAddress, "/health/ready"), cancellationToken);

        if (ready.StatusCode != HttpStatusCode.OK)
        {
            return HealthCheckResult.Unhealthy("Identity is unready.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(identity.BaseAddress, "/internal/v1/probe"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", identity.CreateToken());
        using var response = await client.SendAsync(request, cancellationToken);

        return response.StatusCode == HttpStatusCode.NoContent
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Identity rejected the Playlists probe.");
    }
}
