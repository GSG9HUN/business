using MelodiasMario.Identity.Core.Guilds.Models;

namespace MelodiasMario.Identity.Core.Guilds.UseCases;

/// <summary>
/// Checks stored membership before checking the guild's active premium entitlement.
/// </summary>
public sealed class CheckGuildAccessUseCase : ICheckGuildAccessUseCase
{
    private readonly IGuildAccessRepository _guildAccessRepository;

    public CheckGuildAccessUseCase(IGuildAccessRepository guildAccessRepository)
    {
        _guildAccessRepository = guildAccessRepository;
    }

    public async Task<GuildAccessStatus> ExecuteAsync(
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken)
    {
        var hasAccess = await _guildAccessRepository.HasGuildAccessAsync(
            discordUserId,
            guildId,
            cancellationToken);

        if (!hasAccess)
        {
            return GuildAccessStatus.Forbidden;
        }

        var isPremium = await _guildAccessRepository.IsPremiumAsync(guildId, cancellationToken);

        return isPremium ? GuildAccessStatus.Allowed : GuildAccessStatus.PremiumRequired;
    }
}
