using Npgsql;

namespace MelodiasMario.Playback.Persistence.Database;

/// <summary>One dedicated PostgreSQL session per owner process. A broken connection ends the runtime.</summary>
public sealed class PostgreSqlPlaybackLease : IAsyncDisposable
{
    private const int EpochOrdinal = 0;
    private const int OriginOrdinal = 1;
    private const int SessionIdOrdinal = 2;
    private const string OriginParameter = "origin";
    private const string SessionIdParameter = "sid";
    private const string EpochParameter = "epoch";
    private const int SessionTimeoutSeconds = 5;
    private const int KeepAliveSeconds = 5;
    private static readonly TimeSpan WatchInterval = TimeSpan.FromSeconds(2);
    private const string AcquireLock = " AND pg_try_advisory_lock(72626001)";
    private const string ReadyQuery = """
                                      SELECT current_database() = 'playback_db'
                                          AND current_user = 'playback_runtime'
                                          AND (
                                              SELECT array_agg(version ORDER BY version)
                                              FROM public.playback_schema_migrations
                                          ) = ARRAY[1, 2, 3, 4, 5]
                                          AND has_table_privilege(to_regclass('public.lavalink_owner'), 'UPDATE')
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
    private readonly SemaphoreSlim _sql = new(1, 1);

    /// <summary>Retains the exact session that acquired the advisory lock.</summary>
    private PostgreSqlPlaybackLease(NpgsqlConnection session) => _session = session;

    /// <summary>Requires the expected database, runtime grants and schema before taking ownership.</summary>
    public static async Task<PostgreSqlPlaybackLease> AcquireAsync(string connectionString, CancellationToken ct)
    {
        var settings = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Pooling = false,
            Multiplexing = false,
            CommandTimeout = SessionTimeoutSeconds,
            KeepAlive = KeepAliveSeconds
        };
        var session = new NpgsqlConnection(settings.ConnectionString);

        try
        {
            await session.OpenAsync(ct);
            await using var command = session.CreateCommand();
            command.CommandText = ReadyQuery + AcquireLock;

            if (await command.ExecuteScalarAsync(ct) is not true)
            {
                throw new InvalidOperationException("Playback storage is not ready or another host holds the lease.");
            }

            return new PostgreSqlPlaybackLease(session);
        }
        catch
        {
            await session.DisposeAsync();
            throw;
        }
    }

    /// <summary>Serializes heartbeat and handoff commands on the advisory lock session.</summary>
    private async Task<T> LockedAsync<T>(Func<NpgsqlCommand, Task<T>> action, CancellationToken ct)
    {
        await _sql.WaitAsync(ct);

        try
        {
            await using var command = _session.CreateCommand();
            return await action(command);
        }
        finally
        {
            _sql.Release();
        }
    }

    /// <summary>Reads the current handoff epoch and optional owner from the locked session.</summary>
    public Task<(long Epoch, (Uri Origin, string Id)? Node)> ReadNodeAsync(CancellationToken ct) =>
        LockedAsync<(long, (Uri Origin, string Id)?)>(async command =>
        {
            command.CommandText = "SELECT epoch, origin, session_id FROM public.lavalink_owner WHERE singleton";
            await using var reader = await command.ExecuteReaderAsync(ct);

            if (!await reader.ReadAsync(ct))
            {
                throw new InvalidOperationException("Missing Lavalink ownership record.");
            }

            return (reader.GetInt64(EpochOrdinal), reader.IsDBNull(OriginOrdinal) ? null
                : (new Uri(reader.GetString(OriginOrdinal)), reader.GetString(SessionIdOrdinal)));
        }, ct);

    /// <summary>Commits the next node only when the observed handoff epoch is still current.</summary>
    public Task CommitNodeAsync(long epoch, Uri origin, string sessionId, CancellationToken ct) =>
        LockedAsync(async command =>
        {
            command.CommandText = """
                UPDATE public.lavalink_owner SET epoch = epoch + 1, origin = @origin, session_id = @sid
                WHERE singleton AND epoch = @epoch
                """;
            command.Parameters.AddWithValue(OriginParameter, origin.GetLeftPart(UriPartial.Authority));
            command.Parameters.AddWithValue(SessionIdParameter, sessionId);
            command.Parameters.AddWithValue(EpochParameter, epoch);

            if (await command.ExecuteNonQueryAsync(ct) != 1)
            {
                throw new InvalidOperationException("Lost Lavalink ownership.");
            }

            return true;
        }, ct);

    /// <summary>Fails when the owner session loses readiness or connectivity.</summary>
    public async Task WatchAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(WatchInterval);

        while (await timer.WaitForNextTickAsync(ct))
        {
            var ready = await LockedAsync(async command =>
            {
                command.CommandText = ReadyQuery;
                return await command.ExecuteScalarAsync(ct) is true;
            }, ct);

            if (!ready)
            {
                throw new InvalidOperationException("Playback storage lost readiness.");
            }
        }
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _session.DisposeAsync();
}
