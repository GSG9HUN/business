using MelodiasMario.Identity.Core.Guilds.Models;

namespace MelodiasMario.Identity.Core.Guilds.UseCases;

/// <summary>
/// Lists the user's visible guilds without imposing a premium filter.
/// </summary>
public sealed class GetGuildsUseCase : IGetGuildsUseCase
{
    private readonly IGuildAccessRepository _guildAccessRepository;

    public GetGuildsUseCase(IGuildAccessRepository guildAccessRepository)
    {
        _guildAccessRepository = guildAccessRepository;
    }

    public Task<IReadOnlyList<GuildMembership>> ExecuteAsync(
        ulong discordUserId,
        CancellationToken cancellationToken)
    {
        return _guildAccessRepository.GetGuildsForUserAsync(discordUserId, cancellationToken);
    }
}
