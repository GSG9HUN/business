using Npgsql;

namespace MelodiasMario.Playback.Host.Owner;

/// <summary>One dedicated PostgreSQL session per owner process. A broken connection ends the runtime.</summary>
public sealed class PlaybackLease : IAsyncDisposable
{
    private const string ReadyQuery = """
                                      SELECT current_database() = 'playback_db'
                                          AND current_user = 'playback_runtime'
                                          AND (
                                              SELECT array_agg(version ORDER BY version)
                                              FROM public.playback_schema_migrations
                                          ) = ARRAY[1, 2]
                                          AND NOT has_table_privilege(
                                              'public.playback_schema_migrations',
                                              'INSERT,UPDATE,DELETE,TRUNCATE'
                                          )
                                          AND has_table_privilege(
                                              'public.bot_control_commands',
                                              'UPDATE'
                                          )
                                          AND has_table_privilege(
                                              'public.playback_stream_versions',
                                              'SELECT'
                                          )
                                          AND has_table_privilege(
                                              'public.playback_stream_versions',
                                              'INSERT'
                                          )
                                          AND has_table_privilege(
                                              'public.playback_stream_versions',
                                              'UPDATE'
                                          )
                                      """;

    private readonly NpgsqlConnection _session;

    private PlaybackLease(NpgsqlConnection session) => _session = session;

    public static async Task<PlaybackLease> AcquireAsync(string connectionString, CancellationToken ct)
    {
        var settings = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Pooling = false,
            Multiplexing = false,
            CommandTimeout = 5,
            KeepAlive = 5
        };
        var session = new NpgsqlConnection(settings.ConnectionString);
        try
        {
            await session.OpenAsync(ct);
            await using var command = session.CreateCommand();
            command.CommandText = ReadyQuery + " AND pg_try_advisory_lock(72626001)";
            if (await command.ExecuteScalarAsync(ct) is not true)
            {
                throw new InvalidOperationException("Playback storage is not ready or another host holds the lease.");
            }

            return new PlaybackLease(session);
        }
        catch
        {
            await session.DisposeAsync();
            throw;
        }
    }

    public async Task WatchAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        while (await timer.WaitForNextTickAsync(ct))
        {
            await using var command = _session.CreateCommand();
            command.CommandText = ReadyQuery;
            if (await command.ExecuteScalarAsync(ct) is not true)
            {
                throw new InvalidOperationException("Playback storage lost readiness.");
            }
        }
    }

    public ValueTask DisposeAsync() => _session.DisposeAsync();
}
