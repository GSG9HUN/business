using DC_bot.Interface.Service.Persistence.MobileApps;
using DC_bot.Interface.Service.Persistence.MobileAppUserSettings;
using DC_bot.Interface.Service.Persistence.Models.MobileApps;
using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Core.Authentication.Models;

namespace DC_bot.Repositories.MobileApps;

/// <summary>
/// Preserves the existing profile, settings and membership write order during migration.
/// </summary>
public sealed class LegacyLoginUserRepository : ILoginUserRepository
{
    private readonly IMobileAppUserRepository _mobileAppUserRepository;
    private readonly IMobileAppUserSettingsRepository _mobileAppUserSettingsRepository;

    public LegacyLoginUserRepository(
        IMobileAppUserRepository mobileAppUserRepository,
        IMobileAppUserSettingsRepository mobileAppUserSettingsRepository)
    {
        _mobileAppUserRepository = mobileAppUserRepository;
        _mobileAppUserSettingsRepository = mobileAppUserSettingsRepository;
    }

    public async Task SynchronizeAsync(DiscordLoginIdentity identity, CancellationToken cancellationToken)
    {
        var user = identity.User;
        var userRecord = new MobileAppUserUpsertRecord(
            user.DiscordUserId,
            user.Username,
            user.GlobalName,
            user.Avatar);

        await _mobileAppUserRepository.UpsertUserAsync(userRecord, cancellationToken);
        await _mobileAppUserSettingsRepository.EnsureExistsAsync(user.DiscordUserId, cancellationToken);

        var guildRecords = identity.Guilds.Select(guild => new MobileAppUserGuildUpsertRecord(
            guild.GuildId,
            guild.Name,
            guild.IconHash,
            guild.Permissions,
            guild.IsOwner))
            .ToList();

        await _mobileAppUserRepository.SyncUserGuildsAsync(user.DiscordUserId, guildRecords, cancellationToken);
    }
}
