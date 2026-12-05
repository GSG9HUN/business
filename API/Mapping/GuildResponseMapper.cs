using API.Responses.Guilds;
using DC_bot.Interface.Service.Persistence.Models.GuildBotStatus;
using DC_bot.Interface.Service.Persistence.Models.MobileApps;
using MelodiasMario.Identity.Core.Guilds.Models;

namespace API.Mapping;

/// <summary>
/// Maps Discord membership metadata and Playback presence to the public guild response.
/// </summary>
internal static class GuildResponseMapper
{
    private const ulong AdministratorPermission = 1UL << 3;

    public static GuildSummaryResponse MapGuild(MobileAppUserGuildRecord guild, GuildBotStatusRecord? botStatus = null)
    {
        return MapGuild(
            guild.GuildId,
            guild.Name,
            guild.IconHash,
            guild.IsOwner,
            guild.Permissions,
            botStatus);
    }

    public static GuildSummaryResponse MapGuild(GuildMembership guild, GuildBotStatusRecord? botStatus = null)
    {
        return MapGuild(
            guild.GuildId,
            guild.Name,
            guild.IconHash,
            guild.IsOwner,
            guild.Permissions,
            botStatus);
    }

    public static GuildBotStatusResponse MapBotStatus(GuildBotStatusRecord? botStatus)
    {
        if (botStatus is null)
        {
            return new GuildBotStatusResponse(false, null, 0);
        }

        return new GuildBotStatusResponse(
            botStatus.IsConnectedToVoice,
            botStatus.ConnectedVoiceChannelName,
            botStatus.ConnectedVoiceUserCount);
    }

    public static string? MapGuildIconUrl(MobileAppUserGuildRecord guild)
    {
        return BuildGuildIconUrl(guild.GuildId, guild.IconHash);
    }

    private static GuildSummaryResponse MapGuild(
        ulong guildId,
        string name,
        string? iconHash,
        bool isOwner,
        ulong permissions,
        GuildBotStatusRecord? botStatus)
    {
        var accessLevel = isOwner || (permissions & AdministratorPermission) != 0
            ? "Admin"
            : "Member";

        return new GuildSummaryResponse(
            guildId,
            name,
            BuildGuildIconUrl(guildId, iconHash),
            accessLevel,
            MapBotStatus(botStatus));
    }

    private static string? BuildGuildIconUrl(ulong guildId, string? iconHash)
    {
        if (string.IsNullOrWhiteSpace(iconHash))
        {
            return null;
        }

        var extension = iconHash.StartsWith("a_", StringComparison.Ordinal) ? "gif" : "webp";

        return $"https://cdn.discordapp.com/icons/{guildId}/{iconHash}.{extension}?size=128";
    }
}
