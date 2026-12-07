using MelodiasMario.Identity.Core.Guilds.Models;

namespace MelodiasMario.Identity.Core.Guilds.UseCases;

/// <summary>Runs the CheckGuildAccess operation locally or through the Identity owner.</summary>
public interface ICheckGuildAccessUseCase
{
    Task<GuildAccessStatus> ExecuteAsync(
        ulong discordUserId,
        ulong guildId,
        CancellationToken cancellationToken);
}
