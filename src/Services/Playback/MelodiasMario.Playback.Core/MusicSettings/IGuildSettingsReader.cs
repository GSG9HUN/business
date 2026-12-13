using MelodiasMario.Playback.Core.MusicSettings.Models;

namespace MelodiasMario.Playback.Core.MusicSettings;

public interface IGuildSettingsReader
{
    Task<GuildSettingsSnapshot> ExecuteAsync(ulong guildId, ulong userId, CancellationToken cancellationToken);
}
