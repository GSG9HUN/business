using MelodiasMario.MobileGateway.Core.Playback;

namespace MelodiasMario.MobileGateway.Core.Playlists;

/// <summary>Composes catalog reads with a single batched metadata lookup per request.</summary>
public sealed class PlaylistQueryService(IPlaylistCatalog catalog, ITrackDecoder trackDecoder)
{
    /// <summary>Preserves catalog order and groups tracks without issuing a separate call for each playlist.</summary>
    public async Task<(
        IReadOnlyList<PlaylistSummary> Playlists,
        ILookup<long, PlaylistTrack> Tracks,
        IReadOnlyDictionary<string, TrackMetadata?> Metadata
    )> ListAsync(ulong guildId, CancellationToken cancellationToken)
    {
        var playlists = await catalog.ListAsync(guildId, cancellationToken);
        var ids = playlists.Select(playlist => playlist.Id)
            .ToArray();
        var (tracks, metadata) = await ReadTracksAsync(guildId, ids, cancellationToken);
        return (playlists, tracks.ToLookup(track => track.PlaylistId), metadata);
    }

    /// <summary>Resolves the ordered tracks of the authorized selection.</summary>
    internal async Task<(PlaylistTrack[] Tracks, IReadOnlyDictionary<string, TrackMetadata?> Metadata)> ReadTracksAsync(
        ulong guildId,
        long[] playlistIds,
        CancellationToken cancellationToken
    )
    {
        var tracks = await catalog.TracksAsync(guildId, playlistIds, cancellationToken);
        var identifiers = tracks.Select(track => track.TrackIdentifier);
        var metadata = await trackDecoder.DecodeTracksAsync(guildId, identifiers, cancellationToken);
        return (tracks, metadata);
    }
}
