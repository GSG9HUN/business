using MelodiasMario.Playback.Persistence.Database;
using DC_bot.Interface.Service.Persistence.Models.Playback;
using MelodiasMario.Playback.Core.AudioEffects;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Playback.UseCases;
using MelodiasMario.Playback.Core.Views;
using Microsoft.EntityFrameworkCore;

namespace DC_bot.Repositories.Playback;

/// <summary>Read-only snapshots never bootstrap guilds. Explicit repeat changes use the same transaction as the bot.</summary>
public sealed class PlaybackView<TContext>(
    IDbContextFactory<TContext> factory,
    IAudioEffectPresetRepository presets,
    SetRepeatModeUseCase setRepeat) : IPlaybackView
    where TContext : DbContext, IQueueDbContext
{
    public async Task<PlaybackStateRecord> StateAsync(ulong guildId, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var state = await db.GuildPlaybackStates.AsNoTracking().SingleOrDefaultAsync(row => row.GuildId == guildId, cancellationToken);
        return state is null
            ? new(guildId, false, false, null, null, DateTimeOffset.UtcNow)
            : new(guildId, state.IsRepeating, state.IsRepeatingList, state.CurrentTrackIdentifier, state.QueueItemId,
                state.UpdatedAtUtc, state.IsPaused, state.PositionSeconds, state.PositionUpdatedAtUtc, state.VolumePercent,
                state.AudioEffectsJson, state.SkipVoteCount, state.SkipVotesRequired, state.SkipVotesUpdatedAtUtc);
    }

    public async Task<PresetPage> PresetsAsync(ulong guildId, int page, CancellationToken cancellationToken)
    {
        var count = await presets.CountAsync(guildId, cancellationToken);
        var pages = Math.Max(1, (int)Math.Ceiling(count / 10d));
        page = Math.Clamp(page, 1, pages);
        var items = await presets.ListAsync(guildId, page, cancellationToken);
        return new(page, pages, items.Select(item => item.Name).ToArray());
    }

    public Task<RepeatChangeResult> SetRepeatAsync(ulong guildId, ulong userId, string? mode, CancellationToken cancellationToken) =>
        setRepeat.ExecuteAsync(guildId, mode, cancellationToken);
}
