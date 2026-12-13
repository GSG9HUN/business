using System.Net.Http.Headers;
using System.Net.Http.Json;
using DC_bot.Interface.Service.Persistence.Guilds;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playback.Core.MusicSettings;

namespace DC_bot.Service.BotControl;

/// <summary>Always query the configured Identity owner. A remote failure never falls back to local entitlement.</summary>
public sealed class GuildPremiumAccess(
    IGuildDataRepository guildRepository,
    IHttpClientFactory httpClientFactory,
    InternalClientSettings? identitySettings = null) : IGuildPremiumAccess
{
    public async Task<bool> IsPremiumAsync(ulong guildId, ulong userId, CancellationToken cancellationToken)
    {
        if (identitySettings is null)
        {
            return await guildRepository.IsPremiumAsync(guildId, cancellationToken);
        }

        using var client = httpClientFactory.CreateClient("IdentityLanguage");
        client.BaseAddress = identitySettings.BaseAddress;
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/internal/v1/identity/playback/{guildId}/premium");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", identitySettings.CreateToken(new InternalActor(userId, guildId)));
        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<IdentityReply<bool>>(cancellationToken);
        return result?.Value == true;
    }
}
