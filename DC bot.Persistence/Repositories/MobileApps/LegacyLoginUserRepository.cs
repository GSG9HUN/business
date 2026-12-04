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
    private readonly IMobileAppUserRepository _userRepository;
    private readonly IMobileAppUserSettingsRepository _settingsRepository;

    public LegacyLoginUserRepository(
        IMobileAppUserRepository userRepository,
        IMobileAppUserSettingsRepository settingsRepository)
    {
        _userRepository = userRepository;
        _settingsRepository = settingsRepository;
    }

    public async Task SynchronizeAsync(DiscordLoginIdentity identity, CancellationToken cancellationToken)
    {
        var user = identity.User;
        var userRecord = new MobileAppUserUpsertRecord(
            user.DiscordUserId,
            user.Username,
            user.GlobalName,
            user.Avatar);

        await _userRepository.UpsertUserAsync(userRecord, cancellationToken);
        await _settingsRepository.EnsureExistsAsync(user.DiscordUserId, cancellationToken);

        var guildRecords = identity.Guilds.Select(guild => new MobileAppUserGuildUpsertRecord(
            guild.GuildId,
            guild.Name,
            guild.IconHash,
            guild.Permissions,
            guild.IsOwner))
            .ToList();

        await _userRepository.SyncUserGuildsAsync(user.DiscordUserId, guildRecords, cancellationToken);
    }
}
