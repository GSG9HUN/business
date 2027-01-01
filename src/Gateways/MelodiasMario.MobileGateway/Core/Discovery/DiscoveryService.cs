using MelodiasMario.Discovery.Contracts.Lyrics;
using MelodiasMario.MobileGateway.Core.Playback;

namespace MelodiasMario.MobileGateway.Core.Discovery;

/// <summary>Coordinates personal favorites, lyrics and recommendations against a single captured source.</summary>
public sealed class DiscoveryService(
    ICurrentTrackReader currentTrackReader,
    ITrackDiscovery discovery,
    ITrackDecoder trackDecoder
)
{
    private const int FavoritesPageSize = 10;
    private const int MaximumRecommendations = 20;

    /// <summary>Preserves the owner's order and favorite IDs even when metadata is missing.</summary>
    public async Task<(IReadOnlyList<(long Id, TrackMetadata? Track)> Tracks, bool HasMore)> ListFavoritesAsync(
        ulong guildId,
        ulong userId,
        int page,
        CancellationToken cancellationToken
    )
    {
        var favorites = await discovery.ListAsync(userId, page, clamp: false, cancellationToken);
        var identifiers = favorites.Items.Select(favorite => favorite.TrackIdentifier);
        var metadata = await trackDecoder.DecodeTracksAsync(guildId, identifiers, cancellationToken);
        var tracks = favorites.Items.Select(favorite => (favorite.Id, metadata.GetValueOrDefault(favorite.TrackIdentifier)))
            .ToArray();

        return (tracks, (long)page * FavoritesPageSize < favorites.Total);
    }

    /// <summary>Returns the current URI even when it has no corresponding favorite.</summary>
    public async Task<(long? FavoriteId, string? TrackUri)> CurrentAsync(
        ulong guildId,
        ulong userId,
        CancellationToken cancellationToken
    )
    {
        var seed = await currentTrackReader.CaptureAsync(guildId, cancellationToken);
        var favorite = seed is null ? null : await discovery.FindAsync(userId, seed, cancellationToken);
        return (favorite?.Id, seed?.Uri);
    }

    /// <summary>Skips the write when playback changed since the user selected the track.</summary>
    public async Task<long?> SaveCurrentAsync(ulong guildId, ulong userId, string expectedUri, CancellationToken cancellationToken)
    {
        var seed = await currentTrackReader.CaptureAsync(guildId, cancellationToken);

        if (seed?.Uri is null || seed.Uri != expectedUri)
        {
            return null;
        }

        var saved = await discovery.SaveAsync(userId, seed, cancellationToken);
        return saved.Id;
    }

    /// <summary>Associates lyrics with the source that was current before the provider request.</summary>
    public async Task<(TrackSeed Seed, LyricsResponse Lyrics)?> LyricsAsync(
        ulong guildId,
        ulong userId,
        CancellationToken cancellationToken
    )
    {
        var seed = await currentTrackReader.CaptureAsync(guildId, cancellationToken);
        return seed is null ? null : (seed, await discovery.GetLyricsAsync(userId, seed.Encoded, cancellationToken));
    }

    /// <summary>Excludes the current URI, undecodable candidates and duplicates while retaining provider order.</summary>
    public async Task<(string? TrackUri, IReadOnlyList<TrackMetadata> Tracks)?> RecommendAsync(
        ulong guildId,
        ulong userId,
        CancellationToken cancellationToken
    )
    {
        var seed = await currentTrackReader.CaptureAsync(guildId, cancellationToken);

        if (seed is null)
        {
            return null;
        }

        var candidates = await discovery.RecommendAsync(userId, seed.Source, seed.Identifier, cancellationToken);
        var metadata = await trackDecoder.DecodeTracksAsync(guildId, candidates, cancellationToken);
        var tracks = new List<TrackMetadata>();
        var seen = new HashSet<string>(StringComparer.Ordinal) { seed.Uri ?? string.Empty };

        foreach (var identifier in candidates)
        {
            var track = metadata.GetValueOrDefault(identifier);

            if (track?.Uri is null || !seen.Add(track.Uri))
            {
                continue;
            }

            tracks.Add(track);

            if (tracks.Count == MaximumRecommendations)
            {
                break;
            }
        }

        return (seed.Uri, tracks);
    }
}
