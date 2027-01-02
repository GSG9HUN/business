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
    /// <inheritdoc />
    public async Task<TwentyFourSevenSettingsRecord> GetTwentyFourSevenSettingsAsync(
        ulong guildId,
        CancellationToken cancellationToken = default
    )
    {
        await using var dbContext = await factory.CreateDbContextAsync(cancellationToken);

        var settings = await dbContext.GuildData.AsNoTracking()
            .Where(guild => guild.GuildId == guildId)
            .Select(guild => new TwentyFourSevenSettingsRecord(
                guild.IsTwentyFourSevenEnabled,
                guild.PreferredVoiceChannelId,
                guild.PreferredTextChannelId
            ))
            .SingleOrDefaultAsync(cancellationToken);

        return settings ?? new TwentyFourSevenSettingsRecord(false, null, null);
    }

    /// <summary>
    /// Sets the twenty-four-seven settings for a guild. If enabling, both voice and text channels must be provided.
    /// </summary>
    /// <param name="guildId">The ID of the guild.</param>
    /// <param name="enabled">Whether twenty-four-seven mode is enabled.</param>
    /// <param name="voiceChannelId">The ID of the preferred voice channel.</param>
    /// <param name="textChannelId">The ID of the preferred text channel.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the guild ID is invalid.</exception>
    /// <exception cref="ArgumentException">Thrown when enabling twenty-four-seven mode without providing both voice and text channels.</exception>
    public async Task SetTwentyFourSevenSettingsAsync(
        ulong guildId,
        bool enabled,
        ulong? voiceChannelId,
        ulong? textChannelId,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfZero(guildId);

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

        if (dbContext.ChangeTracker.HasChanges())
        {
            guild.UpdatedAtUtc = DateTimeOffset.UtcNow;

            await dbContext.SaveChangesAsync(cancellationToken);

            await PlaybackRealtimeNotifier.NotifyServerSettingsUpdatedAsync(
                dbContext,
                guildId,
                cancellationToken
            );
        }
        await transaction.CommitAsync(cancellationToken);
    }
}
