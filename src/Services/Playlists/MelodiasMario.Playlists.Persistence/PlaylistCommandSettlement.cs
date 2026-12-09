using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playlists.Persistence;

internal sealed class PlaylistCommandSettlement(PlaylistDbContext db) : IPlaylistCommandSettlement
{
    public async Task<bool> SettleAsync(ulong guildId, string commandId, string type, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        await GuildWriteTransaction.LockAsync(db, guildId, cancellationToken);
        var receipt = await db.Set<CommandReceipt>().SingleOrDefaultAsync(item => item.CommandId == commandId, cancellationToken);

        if (receipt is not null && (receipt.GuildId != guildId || receipt.CommandType != type))
        {
            throw new PlaylistAdmissionException(409);
        }

        if (receipt is null)
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO playlist_closed_commands (guild_id, command_id) VALUES ({(decimal)guildId}, {commandId}) ON CONFLICT DO NOTHING",
                cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return receipt is not null;
    }
}
