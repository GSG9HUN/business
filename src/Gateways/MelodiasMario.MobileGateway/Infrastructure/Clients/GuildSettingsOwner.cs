using System.Text.Json;
using MelodiasMario.MobileGateway.Core.GuildSettings;
using MelodiasMario.MobileGateway.Core.GuildSettings.Models;
using MelodiasMario.MobileGateway.Services.Playback;

namespace MelodiasMario.MobileGateway.Infrastructure.Clients;

/// <summary>Translates between settings edits and the existing owner read and command formats.</summary>
internal sealed class GuildSettingsOwner(PlaybackOwnerClient playback, MobileCommandClient commands) : IGuildSettingsOwner
{
    /// <inheritdoc />
    public async Task<(bool CanManage, IEnumerable<string> RoleIds)> ReadAccessAsync(
        ulong guildId,
        ulong userId,
        CancellationToken cancellationToken
    )
    {
        var access = await playback.GetGuildSettingsAccessAsync(guildId, userId, cancellationToken);
        return (access.CanManage, access.Roles.Select(role => role.Id));
    }

    /// <inheritdoc />
    public Task<BotCommandContract> SubmitAsync(
        ulong guildId,
        ulong userId,
        GuildSettingsEdit edit,
        CancellationToken cancellationToken
    )
    {
        var payload = JsonSerializer.Serialize(new GuildSettingsChange(edit.Setting, edit.Enabled, edit.RoleId));
        return commands.EnqueueAsync(guildId, userId, BotControlCommandTypes.GuildSettings, payload, cancellationToken);
    }
}
