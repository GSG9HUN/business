using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.PlaylistServiceInterface.Models;

namespace MelodiasMario.Playback.Host.Runtime.Music.PlaylistService;

public interface IQueuedPlaylistWriter
{
    Task<AddSongResult> AddTrackAsync(ulong guildId, long playlistId, string source, string commandId, CancellationToken ct);
    Task<ImportPlaylistResult> ImportPlaylistAsync(ulong guildId, string name, string source, CancellationToken ct, string? commandId);
}
