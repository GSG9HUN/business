using MelodiasMario.Playback.Core.AudioEffects;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Playback.UseCases;

namespace MelodiasMario.Playback.Core.Views;

/// <summary>Projects guild state and preset pages and delegates explicit repeat changes to the shared workflow.</summary>
public sealed class PlaybackView(
    IPlaybackStateReader stateReader,
    IAudioEffectPresetRepository presets,
    SetRepeatModeUseCase setRepeat
) : IPlaybackView
{
    /// <summary>Returns a transient idle snapshot for guilds that have never played a track.</summary>
    public async Task<PlaybackStateRecord> StateAsync(ulong guildId, CancellationToken cancellationToken)
    {
        return await stateReader.StateAsync(guildId, cancellationToken)
            ?? new PlaybackStateRecord(
                guildId,
                IsRepeating: false,
                IsRepeatingList: false,
                CurrentTrackIdentifier: null,
                QueueItemId: null,
                UpdatedAtUtc: DateTimeOffset.UtcNow
            );
    }

    /// <summary>Clamps the requested page to the available range, with one empty page for an empty catalog.</summary>
    public async Task<PresetPage> PresetsAsync(ulong guildId, int page, CancellationToken cancellationToken)
    {
        var count = await presets.CountAsync(guildId, cancellationToken);
        var pageCount = (int)Math.Ceiling((double)count / IAudioEffectPresetRepository.PageSize);
        var pages = Math.Max(IAudioEffectPresetRepository.FirstPage, pageCount);
        page = Math.Clamp(page, IAudioEffectPresetRepository.FirstPage, pages);
        var items = await presets.ListAsync(guildId, page, cancellationToken);
        var names = items.Select(item => item.Name)
            .ToArray();

        return new PresetPage(page, pages, names);
    }

    /// <inheritdoc />
    public Task<RepeatChangeResult> SetRepeatAsync(ulong guildId, ulong userId, string? mode, CancellationToken cancellationToken) =>
        setRepeat.ExecuteAsync(guildId, mode, cancellationToken);
}
