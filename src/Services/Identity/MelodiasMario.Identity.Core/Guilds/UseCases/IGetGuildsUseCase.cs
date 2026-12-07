using MelodiasMario.Identity.Core.Guilds.Models;

namespace MelodiasMario.Identity.Core.Guilds.UseCases;

/// <summary>Runs the GetGuilds operation locally or through the Identity owner.</summary>
public interface IGetGuildsUseCase
{
    Task<IReadOnlyList<GuildMembership>> ExecuteAsync(
        ulong discordUserId,
        CancellationToken cancellationToken);
}
