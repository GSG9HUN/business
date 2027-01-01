using System.Net.Http.Headers;
using MelodiasMario.Discovery.Contracts.Favorites;
using MelodiasMario.Identity.Contracts.Constants;
using MelodiasMario.Identity.Contracts.Realtime;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.MobileGateway.Clients.Constants;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace MelodiasMario.MobileGateway.Clients;

/// <summary>
/// Represents a client for interacting with user-related real-time data, providing methods to retrieve favorite revisions and guild revisions for specified user IDs.
/// </summary>
/// <param name="httpClientFactory">The factory used to create HTTP clients.</param>
/// <param name="configuration">The configuration used to read internal client settings.</param>
public sealed class UserRealtimeClient(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration)
{
    private const string FavoriteRevisionsRoute = "/internal/v1/discovery/realtime/favorites?includeOrigins=true";

    private readonly InternalClientSettings _identitySettings =
        InternalClientSettings.Read(configuration, InternalServiceNames.MobileGateway, InternalServiceNames.Identity);

    private readonly InternalClientSettings _discoverySettings =
        InternalClientSettings.Read(configuration, InternalServiceNames.MobileGateway, InternalServiceNames.Discovery);

    /// <summary>
    /// Retrieves the favorite revisions for the specified user IDs by sending a POST request to the internal discovery service.
    /// </summary>
    /// <param name="userIds">The IDs of the users for whom to retrieve favorite revisions.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A dictionary mapping user IDs to their favorite revisions.</returns>
    public Task<Dictionary<ulong, FavoriteRevision>> GetFavoriteRevisionsAsync(
        ulong[] userIds,
        CancellationToken cancellationToken)
    {
        return ReadAsync<FavoriteRevision>(
            _discoverySettings,
            FavoriteRevisionsRoute,
            userIds,
            cancellationToken
        );
    }

    /// <summary>
    /// Retrieves the guild revisions for the specified user IDs by sending a POST request to the internal identity service.
    /// </summary>
    /// <param name="userIds">The IDs of the users for whom to retrieve guild revisions.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A dictionary mapping user IDs to their guild revisions.</returns>
    public Task<Dictionary<ulong, GuildRealtimeRevision>> GetGuildRevisionsAsync(
        ulong[] userIds,
        CancellationToken cancellationToken)
    {
        return ReadAsync<GuildRealtimeRevision>(
            _identitySettings,
            IdentityRoutes.Root + IdentityRoutes.GuildRevisions,
            userIds,
            cancellationToken
        );
    }

    private async Task<Dictionary<ulong, T>> ReadAsync<T>(
        InternalClientSettings settings,
        string path,
        ulong[] userIds,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(settings.BaseAddress, path));

        request.Headers.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme,
            settings.CreateToken()
        );

        request.Content = JsonContent.Create(userIds);

        using var client = httpClientFactory.CreateClient(GatewayClientNames.UserRealtime);

        using var response = await client.SendAsync(request, cancellationToken);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<Dictionary<ulong, T>>(cancellationToken)
            ?? throw new InvalidDataException("Missing realtime revision response.");
    }
}
