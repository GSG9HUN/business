using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Playback.Core.MusicSettings;

namespace DC_bot.Service.BotControl;

/// <summary>Reads local entitlement only when the legacy host runs without the Identity owner.</summary>
internal sealed class GuildPremiumAccess(IGuildRepository guildRepository) : IGuildPremiumAccess
{
    public Task<bool> IsPremiumAsync(ulong guildId, ulong userId, CancellationToken cancellationToken) =>
        guildRepository.IsPremiumAsync(guildId, cancellationToken);
}
