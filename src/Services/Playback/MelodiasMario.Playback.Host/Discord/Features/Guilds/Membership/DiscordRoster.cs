using DSharpPlus.Entities;
using MelodiasMario.Identity.Contracts;

namespace MelodiasMario.Playback.Host.Discord.Features.Guilds.Membership;

/// <summary>Reads all pages from Discord. A partial gateway cache is never a membership snapshot.</summary>
internal static class DiscordRoster
{
    internal static async Task<GuildMembershipSnapshot> ReadAsync(DiscordGuild guild, ulong botId, CancellationToken ct)
    {
        var users = new Dictionary<ulong, ulong>();
        var includesBot = false;
        await foreach (var member in guild.GetAllMembersAsync(ct))
        {
            ct.ThrowIfCancellationRequested();
            includesBot |= member.Id == botId;
            if (!member.IsBot || member.Id == guild.OwnerId)
            {
                users[member.Id] = PermissionMask(member.Permissions);
            }
        }

        if (guild.IsUnavailable || !includesBot || !users.ContainsKey(guild.OwnerId))
        {
            throw new InvalidDataException("Incomplete Discord guild roster.");
        }

        return new GuildMembershipSnapshot(guild.Name, guild.IconHash, guild.OwnerId, users);
    }

    internal static ulong PermissionMask(DiscordPermissions permissions)
    {
        ulong result = 0;
        foreach (var permission in permissions)
        {
            if ((uint)permission < 64)
            {
                result |= 1UL << (int)permission;
            }
        }

        return result;
    }
}
