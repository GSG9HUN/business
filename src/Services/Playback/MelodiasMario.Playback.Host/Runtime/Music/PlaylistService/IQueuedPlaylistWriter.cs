using DC_bot.Interface.Service.Music.PlaylistServiceInterface.Models;

namespace DC_bot.Service.Music.PlaylistService;

public interface IQueuedPlaylistWriter
{
    Task<AddSongResult> AddTrackAsync(ulong guildId, long playlistId, string source, string commandId, CancellationToken ct);
    Task<ImportPlaylistResult> ImportPlaylistAsync(ulong guildId, string name, string source, CancellationToken ct, string? commandId);
}
