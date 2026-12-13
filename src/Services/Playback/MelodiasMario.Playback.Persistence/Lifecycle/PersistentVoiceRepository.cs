using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Lifecycle;

/// <summary>Owns persistent voice fields. Identity bootstraps the shared guild row.</summary>
public sealed class PersistentVoiceRepository<TContext, TGuild>(
    IDbContextFactory<TContext> factory,
    Func<ulong, CancellationToken, Task> ensureGuildAsync) : IPersistentVoiceRepository
    where TContext : DbContext
    where TGuild : class, IPersistentVoiceGuild
{
    public async Task<TwentyFourSevenSettingsRecord> GetTwentyFourSevenSettingsAsync(
        ulong guildId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await factory.CreateDbContextAsync(cancellationToken);

        var settings = await dbContext.Set<TGuild>()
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

        // The shared schema still requires a guild row before saving preferences.
        // Keep the existing separate context boundary until the Playback database owns this data.
        await ensureGuildAsync(guildId, cancellationToken);

        await using var dbContext = await factory.CreateDbContextAsync(cancellationToken);

        var guild = await dbContext.Set<TGuild>()
            .FirstAsync(entity => entity.GuildId == guildId, cancellationToken);

        guild.IsTwentyFourSevenEnabled = enabled;

        if (enabled)
        {
            guild.PreferredVoiceChannelId = voiceChannelId;
            guild.PreferredTextChannelId = textChannelId;
        }

        guild.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
