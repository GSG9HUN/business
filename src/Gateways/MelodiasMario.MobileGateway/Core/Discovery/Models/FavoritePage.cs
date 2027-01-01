namespace MelodiasMario.MobileGateway.Clients.Models;

/// <summary>Describes a page of personal favorites.</summary>
public sealed record FavoritePage(IReadOnlyList<SavedFavorite> Items, int Total, int Page);
