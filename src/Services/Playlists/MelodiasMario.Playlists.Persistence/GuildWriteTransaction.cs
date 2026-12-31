using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Persistence.Database;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MelodiasMario.Playlists.Persistence;

/// <summary>Serialize only this guild. Refresh expired admission after releasing the lock and rolling back.</summary>
internal sealed class GuildWriteTransaction(
    PlaylistDbContext db,
    IPlaylistAdmission playlistAdmission,
    PlaylistWriteOrigin? origin = null
)
{
    internal static Task LockAsync(PlaylistDbContext context, ulong guildId, CancellationToken ct)
    {
        var key = unchecked((long)guildId);
        return context.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({key})", ct);
    }

    /// <summary>Sets the origin before any trigger can run, including early saves and bulk deletes.</summary>
    internal async Task<T> RunAsync<T>(ulong guildId, Func<bool, Task<T>> write, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var grant = await playlistAdmission.GetAsync(guildId, cancellationToken);
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.ReadCommitted, cancellationToken);
            await LockAsync(db, guildId, cancellationToken);

            if (grant.ValidUntilUtc <= DateTimeOffset.UtcNow)
            {
                continue;
            }

            if (origin?.OperationId is { } operationId)
            {
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT set_config('melodias.origin_operation_id', {operationId}, true)",
                    cancellationToken
                );
            }

            var result = await write(grant.Premium);

            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "playlist_command_receipts_pkey" })
            {
                // Different guild locks can race for the same globally unique Playback command.
                throw new PlaylistAdmissionException(409);
            }

            if (grant.ValidUntilUtc <= DateTimeOffset.UtcNow)
            {
                continue;
            }

            await transaction.CommitAsync(cancellationToken);
            return result;
        }

        throw new PlaylistAdmissionException(503);
    }
}
