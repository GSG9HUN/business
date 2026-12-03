using MelodiasMario.Application.Guilds.Models;
using MelodiasMario.Interface.Service.Persistence.GuildBotStatus;
using MelodiasMario.Interface.Service.Persistence.MobileApps;
using MelodiasMario.Interface.Service.Persistence.Models.MobileApps;

namespace MelodiasMario.Application.Guilds.Queries;

/// <summary>Assembles visible guild projections without changing membership or premium policy.</summary>
public sealed class GuildQueryService(IMobileAppUserRepository userRepository, IGuildBotStatusRepository botStatusRepository)
{
    /// <summary>Lists all persisted visible memberships with bot presence, retaining repository order.</summary>
    public async Task<IReadOnlyList<GuildSummary>> ListAsync(ulong discordUserId, CancellationToken cancellationToken)
    {
        var guilds = await userRepository.GetGuildsForUserAsync(discordUserId, cancellationToken);
        var guildIds = guilds.Select(guild => guild.GuildId)
            .ToArray();
        var statuses = await botStatusRepository.GetByGuildIdsAsync(guildIds, cancellationToken);
        return guilds.Select(guild => new GuildSummary(guild, statuses.GetValueOrDefault(guild.GuildId)))
            .ToList();
    }

    /// <summary>Reads one membership before the host's ordered access decision.</summary>
    public Task<MobileAppUserGuildRecord?> GetMembershipAsync(
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken
    )
    {
        return userRepository.GetGuildForUserAsync(discordUserId, guildId, cancellationToken);
    }

    /// <summary>Loads bot presence after access succeeds.</summary>
    public async Task<GuildSummary> GetSummaryAsync(MobileAppUserGuildRecord guild, CancellationToken cancellationToken)
    {
        var statuses = await botStatusRepository.GetByGuildIdsAsync([guild.GuildId], cancellationToken);
        return new GuildSummary(guild, statuses.GetValueOrDefault(guild.GuildId));
    }
}
