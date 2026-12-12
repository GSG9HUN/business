using MelodiasMario.Discovery.Core.Favorites.Models;

namespace MelodiasMario.Discovery.Core.Favorites.UseCases;

/// <summary>Single dispatch point for personal favorites. Only Playback can start the returned track.</summary>
public sealed class FavoriteUseCase(IFavoriteRepository favoriteRepository, GetFavoritesUseCase getFavoritesUseCase,
    SaveFavoriteUseCase saveFavoriteUseCase, RemoveFavoriteUseCase removeFavoriteUseCase)
{
    public async Task<FavoriteResult> ExecuteAsync(ulong userId, FavoriteRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentOutOfRangeException.ThrowIfZero(userId);
        return request switch
        {
            FavoriteRequest.List list => await getFavoritesUseCase.ExecuteAsync(userId, list.Page, list.Clamp, cancellationToken),
            FavoriteRequest.Save save => Single(await saveFavoriteUseCase.ExecuteAsync(userId, save.Track, cancellationToken)),
            FavoriteRequest.Current current => Single(await favoriteRepository.FindByTrackKeyAsync(userId, current.Track.TrackKey(), cancellationToken)),
            FavoriteRequest.Play play => Single(await favoriteRepository.GetAsync(userId, play.Id, cancellationToken)),
            FavoriteRequest.Remove remove => new FavoriteResult([], Removed: await removeFavoriteUseCase.ExecuteAsync(userId, remove.Id, cancellationToken)),
            _ => throw new ArgumentOutOfRangeException(nameof(request))
        };
    }

    private static FavoriteResult Single(FavoriteTrackRecord? item) => new(item is null ? [] : [item]);
}
