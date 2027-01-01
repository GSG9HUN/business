using MelodiasMario.MobileGateway.Core.GuildSettings.Models;

namespace MelodiasMario.MobileGateway.Core.GuildSettings;

/// <summary>Rejects malformed edits before requesting Discord access and checks permission before submission.</summary>
public sealed class UpdateGuildSettings(IGuildSettingsOwner owner)
{
    /// <summary>Returns a validation failure or an accepted command. Playback rechecks permission at execution.</summary>
    internal async Task<(BotCommandContract? Command, string? ErrorCode)> ExecuteAsync(
        ulong guildId,
        ulong userId,
        GuildSettingsEdit edit,
        CancellationToken cancellationToken
    )
    {
        if (!edit.IsWellFormed())
        {
            return (null, GuildSettingsEdit.InvalidSettings);
        }

        var (canManage, roleIds) = await owner.ReadAccessAsync(guildId, userId, cancellationToken);
        var errorCode = edit.Validate(canManage, roleIds);

        if (errorCode is not null)
        {
            return (null, errorCode);
        }

        return (await owner.SubmitAsync(guildId, userId, edit, cancellationToken), null);
    }
}
