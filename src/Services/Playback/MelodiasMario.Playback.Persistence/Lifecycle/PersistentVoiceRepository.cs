using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Persistence.Database;
using MelodiasMario.Playback.Persistence.Queue;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Lifecycle;

/// <summary>Owns persistent voice fields in Playback.</summary>
public sealed class PersistentVoiceRepository(
    IDbContextFactory<PlaybackDbContext> factory) : IPersistentVoiceRepository
{
    public async Task<TwentyFourSevenSettingsRecord> GetTwentyFourSevenSettingsAsync(
        ulong guildId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await factory.CreateDbContextAsync(cancellationToken);

        var settings = await dbContext.GuildData
            .AsNoTracking()
            .Where(guild => guild.GuildId == guildId)
            .Select(guild => new TwentyFourSevenSettingsRecord(
                guild.IsTwentyFourSevenEnabled,
                guild.PreferredVoiceChannelId,
                guild.PreferredTextChannelId))
            .FirstOrDefaultAsync(cancellationToken);

        return settings ?? new TwentyFourSevenSettingsRecord(false, null, null);
    }

    public async Task SetTwentyFourSevenSettingsAsync(
        ulong guildId,
        bool enabled,
        ulong? voiceChannelId,
        ulong? textChannelId,
        CancellationToken cancellationToken = default)
    {
        if (guildId == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(guildId));
        }

        if (enabled && (voiceChannelId is null or 0 || textChannelId is null or 0))
        {
            throw new ArgumentException("Enabling twenty-four-seven mode requires voice and text channels.");
        }

        await using var dbContext = await factory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        await dbContext.EnsureGuildExistsAsync(guildId, cancellationToken);
        var guild = await dbContext.GuildData
            .FirstAsync(entity => entity.GuildId == guildId, cancellationToken);

        guild.IsTwentyFourSevenEnabled = enabled;

        if (enabled)
        {
            guild.PreferredVoiceChannelId = voiceChannelId;
            guild.PreferredTextChannelId = textChannelId;
        }

        guild.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        if (dbContext.ChangeTracker.HasChanges())
        {
            await PlaybackRealtimeNotifier.NotifyServerSettingsUpdatedAsync(
                dbContext,
                guildId,
                cancellationToken
            );
        }
        await transaction.CommitAsync(cancellationToken);
    }
}
