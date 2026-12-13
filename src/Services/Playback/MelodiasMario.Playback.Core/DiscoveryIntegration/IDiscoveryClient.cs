namespace MelodiasMario.Playback.Core.DiscoveryIntegration;

/// <summary>Provider reads and personal favorites. Automatic radio requests may run without a user.</summary>
public interface IDiscoveryClient
{
    Task<DiscoveredTracks> LoadTracksAsync(ulong userId, string query, string mode, CancellationToken cancellationToken);
    Task<string?> GetLyricsAsync(ulong userId, string encoded, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> RecommendAsync(ulong? userId, string source, string identifier, CancellationToken cancellationToken);
    Task<SavedFavorite> SaveAsync(ulong userId, TrackSeed seed, CancellationToken cancellationToken);
    Task<SavedFavorite?> FindAsync(ulong userId, TrackSeed seed, CancellationToken cancellationToken);
    Task<SavedFavorite?> GetAsync(ulong userId, long id, CancellationToken cancellationToken);
    Task<FavoritePage> ListAsync(ulong userId, int page, bool clamp, CancellationToken cancellationToken);
    Task<bool> RemoveAsync(ulong userId, long id, CancellationToken cancellationToken);
}
