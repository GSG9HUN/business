using System.Net.Http.Headers;
using System.Net.Http.Json;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace MelodiasMario.Playback.Infrastructure.Clients;

/// <summary>Synchronizes a guild's language using the service or delegated actor credential.</summary>
public sealed class IdentityLanguageTransport(IHttpClientFactory factory, InternalClientSettings identity)
{
    private const string AvailableRoute = "/available";
    private const string LanguageRoute = "/language";

    /// <summary>Reads the owner language after availability or returns the acknowledged change.</summary>
    public async Task<string?> SynchronizeAsync(ulong guildId, ulong? userId, string? language, CancellationToken cancellationToken)
    {
        InternalActor? actor = userId is { } user ? new InternalActor(user, guildId) : null;
        using var client = factory.CreateClient(IdentityClientRegistration.ClientName);
        client.BaseAddress = identity.BaseAddress;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme,
            identity.CreateToken(actor)
        );
        var path = $"/internal/v1/identity/playback/{guildId}";
        using var response = language is null
            ? await client.PostAsync(path + AvailableRoute, null, cancellationToken)
            : await client.PutAsJsonAsync(path + LanguageRoute, new GuildLanguageChange(language), cancellationToken);
        response.EnsureSuccessStatusCode();
        var reply = await response.Content.ReadFromJsonAsync<IdentityReply<string>>(cancellationToken);

        return reply?.Value;
    }
}
