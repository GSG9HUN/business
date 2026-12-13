using DC_bot.BotControl;
using DC_bot.Configuration;
using DC_bot.Db;
using DC_bot.Entities.BotControl;
using DC_bot.Entities.Playlists;
using DC_bot.Interface.Service.Persistence.Models.Playlists;
using DC_bot.Repositories.Guilds;
using MelodiasMario.Playback.Persistence.Database;
using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DC_bot.Repositories.Playlists;

/// <summary>Checks mutable limits again on each serializable attempt and commits the receipt with the tracks.</summary>
public sealed class PlaylistTrackWriter(
    IDbContextFactory<BotDbContext> dbContextFactory,
    IOptions<PlaylistOptions> playlistOptions) : IPlaylistTrackRepository
{
    private readonly PlaylistTrackLimits _limits = new(
        playlistOptions.Value.MaxPlaylistsPerGuild,
        playlistOptions.Value.MaxTracksPerPlaylist,
        playlistOptions.Value.MaxImportedTracks);

    public async Task<TrackChange?> CheckAppendAsync(
        PlaylistMutationTarget target, string? commandId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var command = await CommandAsync(db, target.GuildId, commandId, BotControlCommandTypes.AddSong, cancellationToken);

        return await CheckAppendAsync(db, target, command, cancellationToken);
    }

    public async Task<TrackChange?> CheckImportAsync(
        ulong guildId, string name, string? commandId, CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var command = await CommandAsync(db, guildId, commandId, BotControlCommandTypes.ImportPlaylist, cancellationToken);

        return await CheckImportAsync(db, guildId, name, command, 0, cancellationToken);
    }

    public Task<TrackChange> AppendAsync(
        PlaylistMutationTarget target, PlaylistTrackInput track, string? commandId, CancellationToken cancellationToken)
    {
        return PostgreSqlConcurrencyHelper.ExecuteInSerializableTransactionWithRetryAsync(
            dbContextFactory, async (db, ct) =>
            {
                var command = await CommandAsync(db, target.GuildId, commandId, BotControlCommandTypes.AddSong, ct);
                var existing = await CheckAppendAsync(db, target, command, ct);

                if (existing is not null)
                {
                    return existing;
                }

                var last = await db.PlaylistTracks.Where(item => item.PlaylistId == target.PlaylistId)
                    .MaxAsync(item => (int?)item.OrderNumber, ct);

                db.PlaylistTracks.Add(new PlaylistTrackEntity
                {
                    PlaylistId = target.PlaylistId,
                    OrderNumber = (last ?? 0) + 1,
                    Source = track.Source,
                    TrackIdentifier = track.TrackIdentifier,
                    TrackUri = track.TrackUri
                });

                if (command is not null)
                {
                    command.PlaylistSavedCount = 1;
                }

                await db.SaveChangesAsync(ct);
                return new TrackChange(TrackChangeStatus.Added, 1);
            }, cancellationToken);
    }

    public async Task<TrackChange> ImportAsync(
        ulong guildId, string name, IReadOnlyList<PlaylistTrackInput> tracks, string? commandId, CancellationToken cancellationToken)
    {
        var snapshot = tracks.Select(track => new PlaylistTrackCreateRecord(
            track.Source, track.TrackIdentifier, track.TrackUri)).ToArray();

        try
        {
            return await PostgreSqlConcurrencyHelper.ExecuteInSerializableTransactionWithRetryAsync(
                dbContextFactory, async (db, ct) =>
                {
                    var command = await CommandAsync(db, guildId, commandId, BotControlCommandTypes.ImportPlaylist, ct);
                    var existing = await CheckImportAsync(db, guildId, name, command, snapshot.Length, ct);

                    if (existing is not null)
                    {
                        return existing;
                    }

                    await GuildDataBootstrapper.EnsureExistsAsync(db, guildId, ct);

                    if (command is not null)
                    {
                        command.PlaylistSavedCount = snapshot.Length;
                    }

                    await PlaylistRepository.InsertSnapshotAsync(db, guildId, name, snapshot, ct);
                    return new TrackChange(TrackChangeStatus.Saved, snapshot.Length);
                }, cancellationToken);
        }
        catch (Exception exception) when (PostgreSqlConcurrencyHelper.IsUniqueViolation(exception))
        {
            return new TrackChange(TrackChangeStatus.AlreadyExists);
        }
    }

    public async Task<TrackChangeStatus> RemoveAsync(
        PlaylistMutationTarget target, int orderNumber, CancellationToken cancellationToken)
    {
        // Pin the original row across retries so a concurrent removal cannot delete its successor.
        await using var lookup = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        if (!await MatchesAsync(lookup, target, cancellationToken))
        {
            return TrackChangeStatus.PlaylistDoesNotExist;
        }

        var original = await lookup.PlaylistTracks.AsNoTracking().SingleOrDefaultAsync(
            item => item.PlaylistId == target.PlaylistId && item.OrderNumber == orderNumber, cancellationToken);

        if (original is null)
        {
            return TrackChangeStatus.SongNotFound;
        }

        return await PostgreSqlConcurrencyHelper.ExecuteInSerializableTransactionWithRetryAsync(
            dbContextFactory, async (db, ct) =>
            {
                if (!await MatchesAsync(db, target, ct))
                {
                    return TrackChangeStatus.PlaylistDoesNotExist;
                }

                var removed = await db.PlaylistTracks.Where(item => item.PlaylistId == target.PlaylistId
                    && item.Id == original.Id && item.OrderNumber == orderNumber).ExecuteDeleteAsync(ct);

                if (removed == 0)
                {
                    return TrackChangeStatus.SongNotFound;
                }

                // Temporary negative positions avoid collisions with the unique playlist/order index.
                var tracks = db.PlaylistTracks.Where(item => item.PlaylistId == target.PlaylistId);
                await tracks.Where(item => item.OrderNumber > orderNumber)
                    .ExecuteUpdateAsync(set => set.SetProperty(item => item.OrderNumber, item => -item.OrderNumber), ct);
                await tracks.Where(item => item.OrderNumber < 0)
                    .ExecuteUpdateAsync(set => set.SetProperty(item => item.OrderNumber, item => -item.OrderNumber - 1), ct);

                return TrackChangeStatus.Removed;
            }, cancellationToken);
    }

    private async Task<TrackChange?> CheckAppendAsync(
        BotDbContext db, PlaylistMutationTarget target, BotControlCommandEntity? command, CancellationToken ct)
    {
        if (command?.PlaylistSavedCount is int saved)
        {
            return new TrackChange(TrackChangeStatus.Added, saved);
        }

        if (!await MatchesAsync(db, target, ct))
        {
            return new TrackChange(TrackChangeStatus.PlaylistDoesNotExist);
        }

        var count = await db.PlaylistTracks.CountAsync(item => item.PlaylistId == target.PlaylistId, ct);

        return !_limits.CanAppend(count)
            && !await GuildPremiumQuery.IsActiveAsync(db, target.GuildId, ct)
            ? new TrackChange(TrackChangeStatus.TrackLimitReached)
            : null;
    }

    private async Task<TrackChange?> CheckImportAsync(
        BotDbContext db, ulong guildId, string name, BotControlCommandEntity? command, int count, CancellationToken ct)
    {
        if (command?.PlaylistSavedCount is int saved)
        {
            return new TrackChange(TrackChangeStatus.Saved, saved);
        }

        var playlists = db.Playlists.Where(item => item.GuildId == guildId);

        if (await playlists.AnyAsync(item => item.Name == name, ct))
        {
            return new TrackChange(TrackChangeStatus.AlreadyExists);
        }

        if (await GuildPremiumQuery.IsActiveAsync(db, guildId, ct))
        {
            return null;
        }

        return _limits.CheckImport(await playlists.CountAsync(ct), count);
    }

    private static Task<bool> MatchesAsync(BotDbContext db, PlaylistMutationTarget target, CancellationToken ct)
    {
        return db.Playlists.AnyAsync(item => item.Id == target.PlaylistId && item.GuildId == target.GuildId
            && (target.ExpectedName == null || item.Name == target.ExpectedName), ct);
    }

    private static async Task<BotControlCommandEntity?> CommandAsync(
        BotDbContext db, ulong guildId, string? commandId, string type, CancellationToken ct)
    {
        if (commandId is null)
        {
            return null;
        }

        return await db.BotControlCommands.SingleAsync(item => item.CommandId == commandId
            && item.GuildId == guildId && item.Type == type, ct);
    }
}
