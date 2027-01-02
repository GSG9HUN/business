namespace MelodiasMario.Discovery.Persistence.Favorites;

/// <summary>Maps the favorite_revisions columns used by this service.</summary>
internal sealed class FavoriteRevisionEntity
{
    /// <summary>User identifier stored in favorite_revisions.</summary>
    public decimal UserId { get; set; }

    /// <summary>Version stored in favorite_revisions.</summary>
    public long Version { get; set; }

    /// <summary>Origins stored in favorite_revisions.</summary>
    public string?[] Origins { get; set; } = [];
}
