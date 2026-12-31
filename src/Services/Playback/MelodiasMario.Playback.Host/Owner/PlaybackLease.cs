using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;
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

    private readonly SemaphoreSlim _sql = new(1, 1);

    // All operations share the physical PostgreSQL session holding pg_try_advisory_lock.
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

    internal Task<(long, NodeSession?)> ReadNodeAsync(CancellationToken ct) =>
        LockedAsync<(long, NodeSession?)>(async command =>
        {
            command.CommandText = "SELECT epoch, origin, session_id FROM public.lavalink_owner WHERE singleton";
            await using var reader = await command.ExecuteReaderAsync(ct);

            if (!await reader.ReadAsync(ct))
            {
                throw new InvalidOperationException("Missing Lavalink ownership record.");
            }

            return (reader.GetInt64(0), reader.IsDBNull(1) ? null
                : new NodeSession(new Uri(reader.GetString(1)), reader.GetString(2)));
        }, ct);

    internal Task CommitNodeAsync(long epoch, NodeSession next, CancellationToken ct) =>
        LockedAsync(async command =>
        {
            command.CommandText = """
                UPDATE public.lavalink_owner SET epoch = epoch + 1, origin = @origin, session_id = @sid
                WHERE singleton AND epoch = @epoch
                """;
            command.Parameters.AddWithValue("origin", next.Origin.GetLeftPart(UriPartial.Authority));
            command.Parameters.AddWithValue("sid", next.Id);
            command.Parameters.AddWithValue("epoch", epoch);

            if (await command.ExecuteNonQueryAsync(ct) != 1)
            {
                throw new InvalidOperationException("Lost Lavalink ownership.");
            }

            return true;
        }, ct);

    public async Task WatchAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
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

    public ValueTask DisposeAsync() => _session.DisposeAsync();
}
