namespace MelodiasMario.MobileGateway.Public.Requests.Playlists;

/// <summary>Playlist creation request sent by the mobile client.</summary>
public sealed record CreatePlaylistRequest(string? PlaylistName);
