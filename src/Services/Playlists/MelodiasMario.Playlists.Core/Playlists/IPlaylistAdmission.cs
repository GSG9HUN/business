namespace MelodiasMario.Playlists.Core.Playlists;

/// <summary>Refresh outside the database transaction. Never reuse admission across requests.</summary>
public interface IPlaylistAdmission
{
    Task<PlaylistAdmission> GetAsync(ulong guildId, CancellationToken cancellationToken);
}

public sealed record PlaylistAdmission(bool Premium, DateTimeOffset ValidUntilUtc);

public sealed class PlaylistAdmissionException(int statusCode) : Exception("Playlist admission failed.")
{
    public int StatusCode => statusCode;
}
