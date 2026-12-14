using System.Net.Http.Headers;
using System.Net.Http.Json;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playback.Core.MusicSettings;

namespace MelodiasMario.Playback.Infrastructure.Clients;

/// <summary>Rechecks the delegated actor's guild entitlement with Identity at execution time.</summary>
public sealed class IdentityPremiumClient(
    IHttpClientFactory httpClientFactory,
    InternalClientSettings identitySettings) : IGuildPremiumAccess
{
    public async Task<bool> IsPremiumAsync(ulong guildId, ulong userId, CancellationToken cancellationToken)
    {
        using var client = httpClientFactory.CreateClient(IdentityClientRegistration.ClientName);
        var address = new Uri(identitySettings.BaseAddress, $"/internal/v1/identity/playback/{guildId}/premium");
        using var request = new HttpRequestMessage(HttpMethod.Get, address);
        var token = identitySettings.CreateToken(new InternalActor(userId, guildId));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<IdentityReply<bool>>(cancellationToken);
        return result?.Value == true;
    }
}
