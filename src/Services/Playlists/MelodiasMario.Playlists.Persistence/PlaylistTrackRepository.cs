using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playlists.Persistence;

/// <summary>Applies playlist track writes under the shared guild transaction.</summary>
internal sealed class PlaylistTrackRepository(
    PlaylistDbContext db, PlaylistStore playlistStore, PlaylistTrackLimits limits,
    GuildWriteTransaction transaction, IPlaylistAdmission playlistAdmission) : IPlaylistTrackRepository
{
    public async Task<TrackChange?> CheckAppendAsync(PlaylistMutationTarget target, string? commandId, CancellationToken ct)
    {
        var grant = await playlistAdmission.GetAsync(target.GuildId, ct);
        return await CheckAppendAsync(target, commandId, grant.Premium, ct);
    }

    public async Task<TrackChange?> CheckImportAsync(ulong guildId, string name, string? commandId, CancellationToken ct)
    {
        var grant = await playlistAdmission.GetAsync(guildId, ct);
        return await CheckImportAsync(guildId, name, commandId, grant.Premium, 0, ct);
    }

    public Task<TrackChange> AppendAsync(PlaylistMutationTarget target, PlaylistTrackInput track, string? commandId, CancellationToken ct)
    {
        return transaction.RunAsync(target.GuildId, async premium =>
        {
            var previous = await CheckAppendAsync(target, commandId, premium, ct);

            if (previous is not null)
            {
                return previous;
            }

            var last = await db.Set<PlaylistTrackEntity>().Where(item => item.PlaylistId == target.PlaylistId)
                .MaxAsync(item => (int?)item.OrderNumber, ct);
            playlistStore.AddTrack(target.PlaylistId, (last ?? 0) + 1, track);
            Record(target.GuildId, commandId, "addSong", 1);
            return new TrackChange(TrackChangeStatus.Added, 1);
        }, ct);
    }

    public Task<TrackChange> ImportAsync(
        ulong guildId, string name, IReadOnlyList<PlaylistTrackInput> tracks, string? commandId, CancellationToken ct)
    {
        return transaction.RunAsync(guildId, async premium =>
        {
            var previous = await CheckImportAsync(guildId, name, commandId, premium, tracks.Count, ct);

            if (previous is not null)
            {
                return previous;
            }

            if (tracks.Count == 0)
            {
                return new TrackChange(TrackChangeStatus.NoTracksFound);
            }

            await playlistStore.InsertAsync(guildId, name, tracks, ct);
            Record(guildId, commandId, "savePlaylist", tracks.Count);
            return new TrackChange(TrackChangeStatus.Saved, tracks.Count);
        }, ct);
    }

    public async Task<TrackChangeStatus> RemoveAsync(PlaylistMutationTarget target, int position, CancellationToken ct)
    {
        if (!await playlistStore.Target(target).AnyAsync(ct))
        {
            return TrackChangeStatus.PlaylistDoesNotExist;
        }

        var tracks = db.Set<PlaylistTrackEntity>().Where(item => item.PlaylistId == target.PlaylistId);
        var originalId = await tracks.Where(item => item.OrderNumber == position).Select(item => (long?)item.Id)
            .SingleOrDefaultAsync(ct);

        if (originalId is null)
        {
            return TrackChangeStatus.SongNotFound;
        }

        return await transaction.RunAsync(target.GuildId, async _ =>
        {
            if (!await playlistStore.Target(target).AnyAsync(ct))
            {
                return TrackChangeStatus.PlaylistDoesNotExist;
            }

            var deleted = await tracks.Where(item => item.Id == originalId && item.OrderNumber == position).ExecuteDeleteAsync(ct);

            if (deleted == 0)
            {
                return TrackChangeStatus.SongNotFound;
            }

            await tracks.Where(item => item.OrderNumber > position)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.OrderNumber, item => -item.OrderNumber), ct);
            await tracks.Where(item => item.OrderNumber < 0)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.OrderNumber, item => -item.OrderNumber - 1), ct);
            return TrackChangeStatus.Removed;
        }, ct);
    }

    private async Task<TrackChange?> CheckAppendAsync(PlaylistMutationTarget target, string? commandId, bool premium, CancellationToken ct)
    {
        var previous = await ReplayAsync(target.GuildId, commandId, "addSong", ct);

        if (previous is not null)
        {
            return previous;
        }

        if (!await playlistStore.Target(target).AnyAsync(ct))
        {
            return new TrackChange(TrackChangeStatus.PlaylistDoesNotExist);
        }

        var count = await db.Set<PlaylistTrackEntity>().CountAsync(item => item.PlaylistId == target.PlaylistId, ct);
        return premium || limits.CanAppend(count) ? null : new TrackChange(TrackChangeStatus.TrackLimitReached);
    }

    private async Task<TrackChange?> CheckImportAsync(
        ulong guildId, string name, string? commandId, bool premium, int count, CancellationToken ct)
    {
        var previous = await ReplayAsync(guildId, commandId, "savePlaylist", ct);

        if (previous is not null)
        {
            return previous;
        }

        if (await playlistStore.ExistsAsync(guildId, name, ct))
        {
            return new TrackChange(TrackChangeStatus.AlreadyExists);
        }

        if (premium)
        {
            return null;
        }

        var total = await db.Set<PlaylistEntity>().CountAsync(item => item.GuildId == guildId, ct);
        return limits.CheckImport(total, count);
    }

    /// <summary>Rejects closed commands before checking for an idempotent replay.</summary>
    private async Task<TrackChange?> ReplayAsync(ulong guildId, string? commandId, string type, CancellationToken ct)
    {
        if (commandId is null)
        {
            return null;
        }

        var closed = await db.Set<ClosedCommandEntity>()
            .AnyAsync(command => command.GuildId == guildId && command.CommandId == commandId, ct);

        if (closed)
        {
            throw new PlaylistAdmissionException(409);
        }

        var receipt = await db.Set<CommandReceipt>()
            .AsNoTracking()
            .Where(item => item.CommandId == commandId)
            .Select(item => new { item.GuildId, item.CommandType, item.SavedCount })
            .SingleOrDefaultAsync(ct);

        if (receipt is null)
        {
            return null;
        }

        if (receipt.GuildId != guildId || receipt.CommandType != type)
        {
            throw new PlaylistAdmissionException(409);
        }

        return new TrackChange(type == "addSong" ? TrackChangeStatus.Added : TrackChangeStatus.Saved, receipt.SavedCount);
    }

    private void Record(ulong guildId, string? commandId, string type, int count)
    {
        if (commandId is not null)
        {
            db.Add(new CommandReceipt { GuildId = guildId, CommandId = commandId, CommandType = type, SavedCount = count });
        }
    }
}
