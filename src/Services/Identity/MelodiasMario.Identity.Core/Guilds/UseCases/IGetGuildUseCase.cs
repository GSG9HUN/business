using MelodiasMario.Identity.Core.Guilds.Models;

namespace MelodiasMario.Identity.Core.Guilds.UseCases;

/// <summary>Runs the GetGuild operation locally or through the Identity owner.</summary>
public interface IGetGuildUseCase
{
    Task<GuildLookupResult> ExecuteAsync(
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken);
}
