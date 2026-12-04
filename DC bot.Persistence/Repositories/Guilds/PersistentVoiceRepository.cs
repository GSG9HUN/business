using DC_bot.Db;
using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using Microsoft.EntityFrameworkCore;

namespace DC_bot.Repositories.Guilds;

/// <summary>
/// Temporary Playback adapter for persistent voice preferences in the shared legacy database.
/// </summary>
internal sealed class PersistentVoiceRepository : IPersistentVoiceRepository
{
    private readonly IDbContextFactory<BotDbContext> _dbContextFactory;
    private readonly IGuildRepository _guildRepository;

    internal PersistentVoiceRepository(
        IDbContextFactory<BotDbContext> dbContextFactory,
        IGuildRepository guildRepository)
    {
        _dbContextFactory = dbContextFactory;
        _guildRepository = guildRepository;
    }

    public async Task<TwentyFourSevenSettingsRecord> GetTwentyFourSevenSettingsAsync(
        ulong guildId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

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

        // The shared schema still requires a guild row before saving preferences.
        // Keep the existing separate context boundary until the Playback database owns this data.
        await _guildRepository.EnsureGuildExistsAsync(guildId, cancellationToken);

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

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
    }
}
