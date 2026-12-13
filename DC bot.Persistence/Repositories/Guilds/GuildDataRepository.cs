using DC_bot.Db;
using DC_bot.Entities.Guilds;
using DC_bot.Interface.Service.Persistence.Guilds;
using DC_bot.Interface.Service.Persistence.Models.Guilds;
using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Persistence.Lifecycle;
using Microsoft.EntityFrameworkCore;

namespace DC_bot.Repositories.Guilds;

/// <summary>
/// Compatibility boundary for existing callers while Identity and Playback are migrated.
/// The two owner-specific repositories share the original database until cutover.
/// </summary>
public class GuildDataRepository : IGuildDataRepository
{
    private readonly IGuildRepository _guildRepository;
    private readonly IPersistentVoiceRepository _persistentVoiceRepository;

    public GuildDataRepository(IDbContextFactory<BotDbContext> dbContextFactory)
    {
        _guildRepository = new GuildIdentityRepository(dbContextFactory);
        _persistentVoiceRepository = new PersistentVoiceRepository<BotDbContext, GuildDataEntity>(dbContextFactory, _guildRepository.EnsureGuildExistsAsync);
    }

    /// <inheritdoc />
    public Task EnsureGuildExistsAsync(
        ulong guildId,
        CancellationToken cancellationToken = default)
    {
        return _guildRepository.EnsureGuildExistsAsync(guildId, cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> IsPremiumAsync(
        ulong guildId,
        CancellationToken cancellationToken = default)
    {
        return _guildRepository.IsPremiumAsync(guildId, cancellationToken);
    }

    /// <inheritdoc />
    public Task UpsertPremiumAsync(
        ulong guildId,
        bool isPremium,
        DateTimeOffset? premiumUntilUtc,
        CancellationToken cancellationToken = default)
    {
        return _guildRepository.UpsertPremiumAsync(
            guildId,
            isPremium,
            premiumUntilUtc,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<TwentyFourSevenSettingsRecord> GetTwentyFourSevenSettingsAsync(
        ulong guildId,
        CancellationToken cancellationToken = default)
    {
        var settings = await _persistentVoiceRepository.GetTwentyFourSevenSettingsAsync(
            guildId,
            cancellationToken);

        return new TwentyFourSevenSettingsRecord(
            settings.IsEnabled,
            settings.VoiceChannelId,
            settings.TextChannelId);
    }

    /// <inheritdoc />
    public Task SetTwentyFourSevenSettingsAsync(
        ulong guildId,
        bool enabled,
        ulong? voiceChannelId,
        ulong? textChannelId,
        CancellationToken cancellationToken = default)
    {
        return _persistentVoiceRepository.SetTwentyFourSevenSettingsAsync(
            guildId,
            enabled,
            voiceChannelId,
            textChannelId,
            cancellationToken);
    }
}
