using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Infrastructure;

/// <summary>Signs requests to Identity and verifies the returned actor and guild before exposing a grant.</summary>
public sealed class IdentityPlaylistClient(
    IHttpClientFactory httpClientFactory,
    InternalClientSettings settings
) : IPlaylistAccessReader
{
    /// <summary>The named client used by the owner and its readiness probe.</summary>
    public const string ClientName = "playlist-identity";

    private const string BearerScheme = "Bearer";
    private const string ReadinessPath = "/health/ready";
    private const string ProbePath = "/internal/v1/probe";
    private const string AccessPath = "/internal/v1/identity/playlists";

    /// <inheritdoc />
    public async Task<PlaylistAccessGrant?> ReadAsync(ulong guildId, ulong userId, CancellationToken cancellationToken)
    {
        var address = new Uri(settings.BaseAddress, $"{AccessPath}/{guildId}/access");
        using var request = new HttpRequestMessage(HttpMethod.Get, address);
        var actor = new InternalActor(userId, guildId);
        request.Headers.Authorization = new AuthenticationHeaderValue(BearerScheme, settings.CreateToken(actor));
        using var client = httpClientFactory.CreateClient(ClientName);
        using var response = await client.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var grant = await response.Content.ReadFromJsonAsync<PlaylistAccessReply>(cancellationToken);

        if (grant is null || grant.GuildId != guildId || grant.UserId != userId)
        {
            throw new HttpRequestException("Identity returned an invalid playlist grant.");
        }

        return new PlaylistAccessGrant(grant.IsMember, grant.IsPremium, grant.CheckedAtUtc, grant.PremiumUntilUtc);
    }

    /// <summary>Verifies both Identity readiness and the signed probe without requesting a user grant.</summary>
    public async Task<bool> IsReadyAsync(CancellationToken cancellationToken)
    {
        using var client = httpClientFactory.CreateClient(ClientName);
        using var ready = await client.GetAsync(new Uri(settings.BaseAddress, ReadinessPath), cancellationToken);

        if (ready.StatusCode != HttpStatusCode.OK)
        {
            return false;
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(settings.BaseAddress, ProbePath));
        request.Headers.Authorization = new AuthenticationHeaderValue(BearerScheme, settings.CreateToken());
        using var response = await client.SendAsync(request, cancellationToken);
        return response.StatusCode == HttpStatusCode.NoContent;
    }
}
