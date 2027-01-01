namespace MelodiasMario.Playlists.Core.Playlists;

/// <summary>Indicates why Identity's observation did not allow the requested operation.</summary>
public sealed class PlaylistAccessException(PlaylistAccessFailure failure) : Exception
{
    /// <summary>The denial reason used by the calling adapter.</summary>
    public PlaylistAccessFailure Failure { get; } = failure;
}
