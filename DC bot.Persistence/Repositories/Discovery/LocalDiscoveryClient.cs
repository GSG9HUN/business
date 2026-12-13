using MelodiasMario.Discovery.Core.Favorites.Models;
using MelodiasMario.Discovery.Core.Favorites.UseCases;
using MelodiasMario.Discovery.Core.Lyrics.UseCases;
using MelodiasMario.Discovery.Core.Recommendations.UseCases;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Core.Search.UseCases;
using MelodiasMario.Playback.Core.DiscoveryIntegration;

namespace DC_bot.Repositories.Discovery;

/// <summary>Runs the same Discovery operations against legacy storage before the single-writer switch.</summary>
internal sealed class LocalDiscoveryClient(FavoriteUseCase favoriteUseCase, GetLyricsUseCase getLyricsUseCase,
    GetRecommendationsUseCase getRecommendationsUseCase, LoadPlaybackTracksUseCase loadPlaybackTracksUseCase) : IDiscoveryClient
{
    public async Task<DiscoveredTracks> LoadTracksAsync(ulong userId, string query, string mode, CancellationToken cancellationToken)
    {
        var result = await ReadAsync(() => loadPlaybackTracksUseCase.ExecuteAsync(query, mode, cancellationToken));
        return new(result.IsPlaylist, result.Tracks);
    }

    public Task<string?> GetLyricsAsync(ulong userId, string encoded, CancellationToken cancellationToken) =>
        ReadAsync(() => getLyricsUseCase.ExecuteAsync(encoded, cancellationToken));

    public Task<IReadOnlyList<string>> RecommendAsync(ulong? userId, string source, string identifier, CancellationToken cancellationToken) =>
        ReadAsync(() => getRecommendationsUseCase.ExecuteAsync(source, identifier, cancellationToken));

    public async Task<SavedFavorite> SaveAsync(ulong userId, TrackSeed seed, CancellationToken cancellationToken) =>
        Map((await favoriteUseCase.ExecuteAsync(userId, new FavoriteRequest.Save(Source(seed)), cancellationToken)).Items.Single());

    public async Task<SavedFavorite?> FindAsync(ulong userId, TrackSeed seed, CancellationToken cancellationToken) =>
        Single(await favoriteUseCase.ExecuteAsync(userId, new FavoriteRequest.Current(Source(seed)), cancellationToken));

    public async Task<SavedFavorite?> GetAsync(ulong userId, long id, CancellationToken cancellationToken) =>
        Single(await favoriteUseCase.ExecuteAsync(userId, new FavoriteRequest.Play(id), cancellationToken));

    public async Task<FavoritePage> ListAsync(ulong userId, int page, bool clamp, CancellationToken cancellationToken)
    {
        var result = await favoriteUseCase.ExecuteAsync(userId, new FavoriteRequest.List(page, clamp), cancellationToken);
        return new FavoritePage(result.Items.Select(Map).ToArray(), result.Total, result.Page);
    }

    public async Task<bool> RemoveAsync(ulong userId, long id, CancellationToken cancellationToken) =>
        (await favoriteUseCase.ExecuteAsync(userId, new FavoriteRequest.Remove(id), cancellationToken)).Removed;

    private static FavoriteSource Source(TrackSeed seed) => new(seed.Source, seed.Identifier, seed.Encoded, seed.Title, seed.Author);

    private static SavedFavorite Map(FavoriteTrackRecord item) => new(item.Id, item.TrackIdentifier, item.Title, item.Author);

    private static SavedFavorite? Single(FavoriteResult result) =>
        result.Items.SingleOrDefault() is { } item ? Map(item) : null;

    private static async Task<T> ReadAsync<T>(Func<Task<T>> read)
    {
        try
        {
            return await read();
        }
        catch (MusicSearchException exception)
        {
            throw new DiscoveryUnavailableException(exception.Code, exception.StatusCode);
        }
    }
}
