using MelodiasMario.Discovery.Core.Favorites.Models;

namespace MelodiasMario.Discovery.Core.Favorites.UseCases;

public sealed class GetFavoritesUseCase(IFavoriteRepository favoriteRepository)
{
    public async Task<FavoriteResult> ExecuteAsync(ulong userId, int page, bool clamp, CancellationToken cancellationToken)
    {
        if (page is < 1 or > 1000000)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        var total = await favoriteRepository.CountAsync(userId, cancellationToken);
        // Discord navigation clamps stale pages. Mobile requests preserve an empty page past the end.
        var selected = clamp ? Math.Min(page, Math.Max(1, (int)Math.Ceiling(total / 10d))) : page;
        var items = await favoriteRepository.ListAsync(userId, selected, cancellationToken);
        return new FavoriteResult(items, total, selected);
    }
}
