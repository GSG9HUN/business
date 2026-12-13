using MelodiasMario.Playback.Core.Playback.Models;

namespace MelodiasMario.Playback.Core.Playback;

/// <summary>Reads or changes the mutually exclusive modes in the playback database.</summary>
public interface IRepeatModeRepository
{
    Task<RepeatMode> GetAsync(ulong guildId, CancellationToken cancellationToken);
    Task<RepeatChangeResult> ChangeAsync(ulong guildId, RepeatMode mode, bool toggle, CancellationToken cancellationToken);
}
