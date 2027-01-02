using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playlists.Persistence;

/// <summary>Closes unresolved commands under the same guild lock as the writer.</summary>
internal sealed class PlaylistCommandSettlement(PlaylistDbContext db) : IPlaylistCommandSettlement
{
    /// <inheritdoc />
    public async Task<bool> SettleAsync(ulong guildId, string commandId, string type, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        await GuildWriteTransaction.LockAsync(db, guildId, cancellationToken);
        var receipt = await db.Set<CommandReceipt>()
            .AsNoTracking()
            .Where(item => item.CommandId == commandId)
            .Select(item => new { item.GuildId, item.CommandType })
            .SingleOrDefaultAsync(cancellationToken);

        if (receipt is not null && (receipt.GuildId != guildId || receipt.CommandType != type))
        {
            throw new PlaylistAdmissionException(409);
        }

        if (receipt is null)
        {
            var closed = await db.Set<ClosedCommandEntity>()
                .AnyAsync(row => row.GuildId == guildId && row.CommandId == commandId, cancellationToken);

            if (!closed)
            {
                db.Add(new ClosedCommandEntity { GuildId = guildId, CommandId = commandId });
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        await transaction.CommitAsync(cancellationToken);
        return receipt is not null;
    }
}
