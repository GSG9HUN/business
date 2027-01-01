using System.Net.Http.Headers;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.Playlists.Contracts.Realtime;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace MelodiasMario.MobileGateway.Clients;

/// <summary>
/// A client for reading playlist events from the Playlists service in real-time.
/// </summary>
/// <param name="factory">The HTTP client factory.</param>
/// <param name="configuration">The application configuration.</param>
public sealed class PlaylistRealtimeClient(IHttpClientFactory factory, IConfiguration configuration)
{
    private readonly InternalClientSettings _settings = InternalClientSettings.Read(
        configuration,
        InternalServiceNames.MobileGateway,
        InternalServiceNames.Playlists
    );

    /// <summary>
    /// Reads a page of playlist events for the specified guild, optionally filtering by events that occurred after a given revision.
    /// </summary>
    /// <param name="guildId">The ID of the guild.</param>
    /// <param name="after">The revision after which to filter events.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A page of playlist events.</returns>
    /// <exception cref="InvalidDataException"></exception>
    public async Task<PlaylistEventPage> ReadAsync(ulong guildId, long? after, CancellationToken ct)
    {
        var path = $"/internal/v1/playlists/realtime/{guildId}";

        if (after.HasValue)
        {
            path += $"?after={after.Value}";
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(_settings.BaseAddress, path));

        request.Headers.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme,
            _settings.CreateToken()
        );

        using var client = factory.CreateClient(InternalServiceNames.Playlists);
        using var response = await client.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<PlaylistEventPage>(cancellationToken: ct)
               ?? throw new InvalidDataException("Missing playlist event page.");
    }
}
