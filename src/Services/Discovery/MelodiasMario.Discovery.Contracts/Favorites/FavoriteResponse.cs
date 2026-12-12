namespace MelodiasMario.Discovery.Contracts.Favorites;

public sealed record FavoriteResponse(IReadOnlyList<FavoriteItem> Items, int Total, int Page, bool Removed);
