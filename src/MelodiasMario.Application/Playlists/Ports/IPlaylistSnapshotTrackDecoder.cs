using MelodiasMario.Application.Playlists.Models;

namespace MelodiasMario.Application.Playlists.Ports;


/// <summary>Decodes captured source identities without depending on a live player.</summary>
public interface IPlaylistSnapshotTrackDecoder
{
    /// <summary>Returns decoded metadata, or null when the persisted identity cannot be parsed.</summary>
    PlaylistSnapshotTrack? TryDecode(string identifier);
}
