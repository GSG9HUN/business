using System.Net.Http.Headers;
using System.Text.Json;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.Models;

namespace MelodiasMario.Playback.Infrastructure.Discord;

/// <summary>Reads fresh Discord membership, permissions and roles using the existing bot token.</summary>
public sealed class DiscordGuildSettingsClient(HttpClient httpClient, string? botToken) : IGuildSettingsAccess
{
    /// <summary>Checks live guild membership and computes guild-wide management permissions.</summary>
    public async Task<GuildSettingsAccess> ReadAsync(ulong guildId, ulong userId, CancellationToken cancellationToken)
    {
        var token = botToken;

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new HttpRequestException("Discord guild settings transport is not configured.");
        }

        using var guild = await GetAsync($"guilds/{guildId}", token, cancellationToken);
        using var member = await GetAsync($"guilds/{guildId}/members/{userId}", token, cancellationToken);
        var memberRoles = member.RootElement.GetProperty("roles").EnumerateArray()
            .Select(role => role.GetString()!)
            .ToHashSet(StringComparer.Ordinal);
        ulong permissions = 0;
        var roles = new List<GuildSettingsRole>();

        foreach (var role in guild.RootElement.GetProperty("roles").EnumerateArray())
        {
            var roleId = role.GetProperty("id").GetString()!;

            if (roleId == guildId.ToString() || memberRoles.Contains(roleId))
            {
                permissions |= ulong.Parse(role.GetProperty("permissions").GetString()!,
                    System.Globalization.CultureInfo.InvariantCulture);
            }

            if (roleId != guildId.ToString())
            {
                roles.Add(new GuildSettingsRole(roleId, role.GetProperty("name").GetString()!));
            }
        }

        var canManage = guild.RootElement.GetProperty("owner_id").GetString() == userId.ToString()
            || (permissions & (8UL | 32UL)) != 0;
        return new GuildSettingsAccess(guild.RootElement.GetProperty("name").GetString()!, canManage,
            roles.OrderBy(role => role.Name, StringComparer.OrdinalIgnoreCase).ToArray());
    }

    /// <summary>Reads one fixed Discord API route using bot authentication and cancellable HTTP.</summary>
    private async Task<JsonDocument> GetAsync(string route, string token, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://discord.com/api/v10/" + route);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bot", token);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
    }
}
