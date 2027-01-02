using System.Data.Common;
using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace MelodiasMario.Playback.Persistence.Database;

/// <summary>One dedicated PostgreSQL session per owner process. A broken connection ends the runtime.</summary>
public sealed class PostgreSqlPlaybackLease : IAsyncDisposable
{
    private const int SessionTimeoutSeconds = 5;
    private const int KeepAliveSeconds = 5;
    private static readonly TimeSpan WatchInterval = TimeSpan.FromSeconds(2);
    private const long OwnerLock = 72626001;
    private const int FirstVersion = 1;
    private const int LatestVersion = 5;
    private const string DatabaseName = "playback_db";
    private const string RoleName = "playback_runtime";
    private const string StreamVersions = "public.playback_stream_versions";

    private readonly NpgsqlConnection _session;
    private readonly DbContextOptions<PlaybackDbContext> _options;
    private readonly SemaphoreSlim _sql = new(1, 1);

    /// <summary>All operations borrow the already open, unpooled session holding the advisory lock.</summary>
    private PostgreSqlPlaybackLease(NpgsqlConnection session)
    {
        _session = session;
        _options = new DbContextOptionsBuilder<PlaybackDbContext>().UseNpgsql(session)
            .AddInterceptors(new LeaseConnectionGuard())
            .Options;
    }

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
            var lease = new PostgreSqlPlaybackLease(session);

            if (!await lease.CheckSessionAsync(acquire: true, ct))
            {
                throw new InvalidOperationException("Playback storage is not ready or another host holds the lease.");
            }

            return lease;
        }
        catch
        {
            await session.DisposeAsync();
            throw;
        }
    }

    /// <summary>Serializes heartbeat and handoff commands on the advisory lock session.</summary>
    private async Task<T> LockedAsync<T>(Func<PlaybackDbContext, Task<T>> action, CancellationToken ct)
    {
        await _sql.WaitAsync(ct);

        try
        {
            await using var db = new PlaybackDbContext(_options);
            return await action(db);
        }
        finally
        {
            _sql.Release();
        }
    }

    /// <summary>Reads the current handoff epoch and optional owner from the locked session.</summary>
    public Task<(long Epoch, (Uri Origin, string Id)? Node)> ReadNodeAsync(CancellationToken ct)
    {
        return LockedAsync<(long, (Uri Origin, string Id)?)>(
            async db =>
            {
                var node = await db.Set<LavalinkOwnerEntity>()
                    .AsNoTracking()
                    .Where(owner => owner.Singleton)
                    .Select(owner => new { owner.Epoch, owner.Origin, owner.SessionId })
                    .SingleOrDefaultAsync(ct)
                    ?? throw new InvalidOperationException("Missing Lavalink ownership record.");

                return (node.Epoch, node.Origin is null ? null : (new Uri(node.Origin), node.SessionId!));
            },
            ct
        );
    }

    /// <summary>Commits the next node only when the observed handoff epoch is still current.</summary>
    public Task CommitNodeAsync(long epoch, Uri origin, string sessionId, CancellationToken ct)
    {
        return LockedAsync(
            async db =>
            {
                var authority = origin.GetLeftPart(UriPartial.Authority);
                var changed = await db.Set<LavalinkOwnerEntity>()
                    .Where(owner => owner.Singleton && owner.Epoch == epoch)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(owner => owner.Epoch, owner => owner.Epoch + 1)
                            .SetProperty(owner => owner.Origin, authority)
                            .SetProperty(owner => owner.SessionId, sessionId),
                        ct
                    );

                if (changed != 1)
                {
                    throw new InvalidOperationException("Lost Lavalink ownership.");
                }

                return changed;
            },
            ct
        );
    }

    /// <summary>Checks privileges and migration state. Only the initial check may acquire the session lock.</summary>
    private Task<bool> CheckSessionAsync(bool acquire, CancellationToken ct)
    {
        return LockedAsync(db => CheckStorageAsync(db, acquire, ct), ct);
    }

    /// <summary>Only a validated runtime role can attempt to acquire the session lock.</summary>
    private static Task<bool> CheckStorageAsync(PlaybackDbContext db, bool acquire, CancellationToken ct)
    {
        var ready = db.CurrentRole().Where(role => Pg.CurrentDatabase() == DatabaseName
            && role.Name == RoleName
            && db.Set<SchemaMigration>()
                .GroupBy(migration => true)
                .Any(history => history.Count() == LatestVersion
                    && history.Min(migration => migration.Version) == FirstVersion
                    && history.Max(migration => migration.Version) == LatestVersion)
            && Pg.HasTable("public.lavalink_owner", "UPDATE")
            && !Pg.HasTable("public.playback_schema_migrations", "INSERT,UPDATE,DELETE,TRUNCATE")
            && Pg.HasTable("public.bot_control_commands", "UPDATE")
            && Pg.HasTable(StreamVersions, "SELECT")
            && Pg.HasTable(StreamVersions, "INSERT")
            && Pg.HasTable(StreamVersions, "UPDATE"));

        return acquire
            ? ready.Select(role => Pg.TryLease(OwnerLock))
                .SingleOrDefaultAsync(ct)
            : ready.AnyAsync(ct);
    }

    /// <summary>Fails when the owner session loses readiness or connectivity.</summary>
    public async Task WatchAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(WatchInterval);

        while (await timer.WaitForNextTickAsync(ct))
        {
            if (!await CheckSessionAsync(acquire: false, ct))
            {
                throw new InvalidOperationException("Playback storage lost readiness.");
            }
        }
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _session.DisposeAsync();

    /// <summary>A replacement PostgreSQL session would not hold the advisory lock. Fail before EF can reconnect.</summary>
    private sealed class LeaseConnectionGuard : DbConnectionInterceptor
    {
        private const string LostSession = "Playback lease connection was lost.";

        /// <inheritdoc />
        public override InterceptionResult ConnectionOpening(
            DbConnection connection,
            ConnectionEventData eventData,
            InterceptionResult result
        )
        {
            throw new InvalidOperationException(LostSession);
        }

        /// <inheritdoc />
        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(
            DbConnection connection,
            ConnectionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default
        )
        {
            throw new InvalidOperationException(LostSession);
        }
    }
}
