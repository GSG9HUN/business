namespace MelodiasMario.Playback.Core.DiscoveryIntegration;

public sealed record FavoritePage(IReadOnlyList<SavedFavorite> Items, int Total, int Page);
