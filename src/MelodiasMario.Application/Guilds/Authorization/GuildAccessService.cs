using MelodiasMario.Interface.Service.Persistence.Guilds;
using MelodiasMario.Interface.Service.Persistence.MobileApps;

namespace MelodiasMario.Application.Guilds.Authorization;

/// <summary>Owns the ordered persisted membership and active premium authorization policy.</summary>
public sealed class GuildAccessService(IMobileAppUserRepository userRepository, IGuildDataRepository guildRepository)
{
    /// <summary>Checks membership before querying premium, preserving short-circuit authorization behavior.</summary>
    public async Task<GuildAccessResult> CheckAsync(ulong discordUserId, ulong guildId, CancellationToken cancellationToken)
    {
        var hasMembership = await userRepository.HasGuildAccessAsync(discordUserId, guildId, cancellationToken);

        if (!hasMembership)
        {
            return GuildAccessResult.Forbidden;
        }

        if (!await guildRepository.IsPremiumAsync(guildId, cancellationToken))
        {
            return GuildAccessResult.PremiumRequired;
        }

        return GuildAccessResult.Allowed;
    }
}
