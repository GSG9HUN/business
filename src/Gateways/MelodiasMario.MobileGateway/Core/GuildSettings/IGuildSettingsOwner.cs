using MelodiasMario.MobileGateway.Core.GuildSettings.Models;

namespace MelodiasMario.MobileGateway.Core.GuildSettings;

/// <summary>Separates the current permission check from the durable submission to Playback.</summary>
public interface IGuildSettingsOwner
{
    /// <summary>Reads the actor's current permission and available guild roles.</summary>
    Task<(bool CanManage, IEnumerable<string> RoleIds)> ReadAccessAsync(
        ulong guildId,
        ulong userId,
        CancellationToken cancellationToken
    );

    /// <summary>Submits an authorized edit once and returns the pending command.</summary>
    Task<BotCommandContract> SubmitAsync(ulong guildId, ulong userId, GuildSettingsEdit edit, CancellationToken cancellationToken);
}
