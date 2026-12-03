namespace MelodiasMario.Application.Discovery.Models;

/// <summary>Transfers an owner-scoped favorite page and its count without presentation formatting.</summary>
/// <param name="Items">The existing persisted favorite records.</param>
/// <param name="Number">The selected page number.</param>
/// <param name="PageCount">The number of nonempty pages, with one empty page retained.</param>
/// <param name="TotalItems">The total owner-scoped count.</param>
public sealed record FavoritePage(IReadOnlyList<FavoriteTrackRecord> Items, int Number, int PageCount, int TotalItems);
