using DC_bot.Configuration;
using DC_bot.Interface.Service.Persistence.Exceptions;
using DC_bot.Interface.Service.Persistence.Models.Playlists;
using DC_bot.Interface.Service.Persistence.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using Microsoft.Extensions.Options;
using OwnerPlaylistRepository = MelodiasMario.Playlists.Core.Playlists.IPlaylistRepository;

namespace DC_bot.Repositories.Playlists;

/// <summary>
/// Adapts the legacy store until the Playlists database owns the atomic write boundary.
/// </summary>
public sealed class LegacyPlaylistRepository : OwnerPlaylistRepository
{
    private readonly IPlaylistRepository _playlistRepository;
    private readonly IPlaylistTrackRepository _playlistTrackRepository;
    private readonly IOptions<PlaylistOptions> _playlistOptions;

    public LegacyPlaylistRepository(
        IPlaylistRepository playlistRepository,
        IPlaylistTrackRepository playlistTrackRepository,
        IOptions<PlaylistOptions> playlistOptions)
    {
        _playlistRepository = playlistRepository;
        _playlistTrackRepository = playlistTrackRepository;
        _playlistOptions = playlistOptions;
    }

    public Task<bool> DeleteAsync(PlaylistMutationTarget target, CancellationToken cancellationToken)
    {
        return _playlistRepository.DeleteAsync(target.GuildId, target.PlaylistId, target.ExpectedName, cancellationToken);
    }

    public async Task<PlaylistMutationStatus> RenameAsync(
        PlaylistMutationTarget target,
        string newName,
        CancellationToken cancellationToken)
    {
        try
        {
            var renamed = await _playlistRepository.RenameAsync(
                target.GuildId, target.PlaylistId, target.ExpectedName, newName, cancellationToken);

            return renamed ? PlaylistMutationStatus.Updated : PlaylistMutationStatus.TargetChanged;
        }
        catch (UniqueConstraintConflictException)
        {
            return PlaylistMutationStatus.AlreadyExists;
        }
    }

    public Task<bool> SetArtworkAsync(
        PlaylistMutationTarget target,
        string? artworkUri,
        CancellationToken cancellationToken)
    {
        return _playlistRepository.SetArtworkAsync(
            target.GuildId, target.PlaylistId, target.ExpectedName, artworkUri, cancellationToken);
    }

    public Task<bool> ExistsAsync(
        ulong guildId,
        string playlistName,
        CancellationToken cancellationToken)
    {
        return _playlistRepository.ExistsAsync(guildId, playlistName, cancellationToken);
    }

    public async Task<PlaylistCreationResult> CreateEmptyAsync(
        ulong guildId,
        string playlistName,
        CancellationToken cancellationToken)
    {
        var playlistOptions = _playlistOptions.Value;

        try
        {
            var playlistId = await _playlistRepository.CreateSnapshotAsync(
                guildId,
                playlistName,
                [],
                playlistOptions.MaxPlaylistsPerGuild,
                playlistOptions.MaxTracksPerPlaylist,
                cancellationToken);

            return playlistId is null
                ? new PlaylistCreationResult(PlaylistCreationStatus.LimitReached, playlistName, null)
                : new PlaylistCreationResult(PlaylistCreationStatus.Created, playlistName, playlistId);
        }
        catch (UniqueConstraintConflictException)
        {
            return new PlaylistCreationResult(PlaylistCreationStatus.AlreadyExists, playlistName, null);
        }
    }

    public async Task<IReadOnlyList<PlaylistSummary>> GetByGuildAsync(
        ulong guildId,
        CancellationToken cancellationToken)
    {
        var playlists = await _playlistRepository.GetByGuildAsync(guildId, cancellationToken);

        return playlists.Select(playlist => new PlaylistSummary(
            playlist.Id,
            playlist.GuildId,
            playlist.Name,
            playlist.TrackCount,
            playlist.ArtworkUri)).ToArray();
    }

    public async Task<PlaylistMetadata?> GetByGuildAndNameAsync(
        ulong guildId,
        string playlistName,
        CancellationToken cancellationToken)
    {
        var playlist = await _playlistRepository.GetByGuildAndNameAsync(
            guildId,
            playlistName,
            cancellationToken);

        return MapMetadata(playlist);
    }

    public async Task<PlaylistMetadata?> GetByIdAsync(
        long playlistId,
        CancellationToken cancellationToken)
    {
        var playlist = await _playlistRepository.GetByIdAsync(playlistId, cancellationToken);

        return MapMetadata(playlist);
    }

    public async Task<IReadOnlyList<PlaylistTrack>> GetTracksAsync(
        long playlistId,
        CancellationToken cancellationToken)
    {
        var tracks = await _playlistTrackRepository.GetByPlaylistIdOrderedAsync(playlistId, cancellationToken);

        return tracks.Select(MapTrack).ToArray();
    }

    public async Task<IReadOnlyList<PlaylistTrack>> GetTracksForPlaylistsAsync(
        IReadOnlyCollection<long> playlistIds,
        CancellationToken cancellationToken)
    {
        var tracks = await _playlistTrackRepository.GetByPlaylistIdsOrderedAsync(playlistIds, cancellationToken);

        return tracks.Select(MapTrack).ToArray();
    }

    /// <summary>
    /// Keeps the existing SDK-specific presentation mappers compatible until host relocation.
    /// </summary>
    public static PlaylistTrackRecord ToLegacyTrack(PlaylistTrack track)
    {
        return new PlaylistTrackRecord(
            track.Id,
            track.PlaylistId,
            track.OrderNumber,
            track.Source,
            track.TrackIdentifier,
            track.TrackUri);
    }

    private static PlaylistMetadata? MapMetadata(PlaylistRecord? playlist)
    {
        if (playlist is null)
        {
            return null;
        }

        return new PlaylistMetadata(playlist.Id, playlist.GuildId, playlist.Name, playlist.ArtworkUri);
    }

    private static PlaylistTrack MapTrack(PlaylistTrackRecord track)
    {
        return new PlaylistTrack(
            track.Id,
            track.PlaylistId,
            track.OrderNumber,
            track.Source,
            track.TrackIdentifier,
            track.TrackUri);
    }
}
