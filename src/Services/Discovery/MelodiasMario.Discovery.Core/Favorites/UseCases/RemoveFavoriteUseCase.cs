namespace MelodiasMario.Discovery.Core.Favorites.UseCases;

public sealed class RemoveFavoriteUseCase(IFavoriteRepository favoriteRepository)
{
    public Task<bool> ExecuteAsync(ulong userId, long favoriteId, CancellationToken cancellationToken)
    {
        return favoriteRepository.RemoveAsync(userId, favoriteId, cancellationToken);
    }
}
