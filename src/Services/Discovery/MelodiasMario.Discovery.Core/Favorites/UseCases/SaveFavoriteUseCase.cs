using MelodiasMario.Discovery.Core.Favorites.Models;

namespace MelodiasMario.Discovery.Core.Favorites.UseCases;

public sealed class SaveFavoriteUseCase(IFavoriteRepository favoriteRepository)
{
    public Task<FavoriteTrackRecord> ExecuteAsync(ulong userId, FavoriteSource track, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(track.Encoded);
        ArgumentNullException.ThrowIfNull(track.Title);
        ArgumentNullException.ThrowIfNull(track.Author);
        return favoriteRepository.AddAsync(userId, track.TrackKey(), track.Encoded, track.Title, track.Author, cancellationToken);
    }
}
