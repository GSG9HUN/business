namespace MelodiasMario.Playlists.Contracts.Catalog.Constants;

/// <summary>Describes admission failures returned by the playlist owner.</summary>
public static class PlaylistAdmissionHeaders
{
    /// <summary>Carries the reason for rejecting a playlist request.</summary>
    public const string Denial = "X-Playlist-Denial";

    /// <summary>Indicates that a playlist operation requires premium access.</summary>
    public const string PremiumRequired = "PremiumRequired";
}
