using MelodiasMario.Discovery.Contracts.Lyrics;

namespace MelodiasMario.MobileGateway.Core.Discovery;

/// <summary>Exposes discovery operations scoped to a user or captured source.</summary>
public interface ITrackDiscovery
{
    /// <summary>Looks up the current source in a user's favorites.</summary>
    Task<SavedFavorite?> FindAsync(ulong userId, TrackSeed seed, CancellationToken cancellationToken);

    /// <summary>Saves a source after its URI has been checked against the mobile selection.</summary>
    Task<SavedFavorite> SaveAsync(ulong userId, TrackSeed seed, CancellationToken cancellationToken);

    /// <summary>Reads a page of personal favorites.</summary>
    Task<FavoritePage> ListAsync(ulong userId, int page, bool clamp, CancellationToken cancellationToken);

    /// <summary>Removes a personal favorite by identifier.</summary>
    Task<bool> RemoveAsync(ulong userId, long id, CancellationToken cancellationToken);

    /// <summary>Fetches timed or plain lyrics for a captured track.</summary>
    Task<LyricsResponse> GetLyricsAsync(ulong userId, string encoded, CancellationToken cancellationToken);

    /// <summary>Returns candidate identifiers in provider order.</summary>
    Task<IReadOnlyList<string>> RecommendAsync(ulong? userId, string source, string identifier, CancellationToken cancellationToken);
}
