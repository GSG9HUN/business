using DC_bot.Interface.Service.Persistence.Models.Playback;
using MelodiasMario.Playback.Core.Playback.Models;

namespace MelodiasMario.Playback.Core.Views;

public interface IPlaybackView
{
    Task<PlaybackStateRecord> StateAsync(ulong guildId, CancellationToken cancellationToken);
    Task<PresetPage> PresetsAsync(ulong guildId, int page, CancellationToken cancellationToken);
    Task<RepeatChangeResult> SetRepeatAsync(ulong guildId, ulong userId, string? mode, CancellationToken cancellationToken);
}

public sealed record PresetPage(int Page, int Pages, string[] Names);
