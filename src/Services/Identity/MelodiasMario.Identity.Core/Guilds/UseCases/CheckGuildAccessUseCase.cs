using MelodiasMario.Identity.Core.Guilds.Models;

namespace MelodiasMario.Identity.Core.Guilds.UseCases;

/// <summary>
/// Checks stored membership before checking the guild's active premium entitlement.
/// </summary>
public sealed class CheckGuildAccessUseCase
{
    private readonly IGuildAccessRepository _repository;

    public CheckGuildAccessUseCase(IGuildAccessRepository repository)
    {
        _repository = repository;
    }

    public async Task<GuildAccessStatus> ExecuteAsync(
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken)
    {
        var hasAccess = await _repository.HasGuildAccessAsync(
            discordUserId,
            guildId,
            cancellationToken);

        if (!hasAccess)
        {
            return GuildAccessStatus.Forbidden;
        }

        var isPremium = await _repository.IsPremiumAsync(guildId, cancellationToken);

        return isPremium ? GuildAccessStatus.Allowed : GuildAccessStatus.PremiumRequired;
    }
}
