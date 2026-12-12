namespace MelodiasMario.Discovery.Core.Favorites.Models;

public sealed record FavoriteResult(IReadOnlyList<FavoriteTrackRecord> Items, int Total = 0, int Page = 1, bool Removed = false);
