using MelodiasMario.Identity.Core.Guilds.Models;

namespace MelodiasMario.Identity.Core.Guilds.UseCases;

/// <summary>
/// Lists the user's visible guilds without imposing a premium filter.
/// </summary>
public sealed class GetGuildsUseCase
{
    private readonly IGuildAccessRepository _repository;

    public GetGuildsUseCase(IGuildAccessRepository repository)
    {
        _repository = repository;
    }

    public Task<IReadOnlyList<GuildMembership>> ExecuteAsync(
        ulong discordUserId,
        CancellationToken cancellationToken)
    {
        return _repository.GetGuildsForUserAsync(discordUserId, cancellationToken);
    }
}
