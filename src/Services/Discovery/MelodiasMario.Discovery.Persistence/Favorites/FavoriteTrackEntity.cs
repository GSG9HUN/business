namespace MelodiasMario.Discovery.Persistence.Favorites;

/// <summary>Maps the favorite_track columns used by this service.</summary>
internal sealed class FavoriteTrackEntity
{
    /// <summary>identifier stored in favorite_track.</summary>
    public long Id { get; set; }

    /// <summary>User identifier stored in favorite_track.</summary>
    public decimal UserId { get; set; }

    /// <summary>Track Key stored in favorite_track.</summary>
    public string TrackKey { get; set; } = null!;

    /// <summary>Track Identifier stored in favorite_track.</summary>
    public string TrackIdentifier { get; set; } = null!;

    /// <summary>Title stored in favorite_track.</summary>
    public string Title { get; set; } = null!;

    /// <summary>Author stored in favorite_track.</summary>
    public string Author { get; set; } = null!;

    /// <summary>Added At Utc stored in favorite_track.</summary>
    public DateTimeOffset AddedAtUtc { get; set; }
}
