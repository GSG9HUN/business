using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.Playback.Core.MusicSettings.Models;
using MelodiasMario.Playback.Core.MusicSettings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MelodiasMario.Playback.Infrastructure.Clients;

/// <summary>Fetches Identity grants with service credentials and bounded, non-redirecting HTTP requests.</summary>
public sealed class IdentityGrantSource(IHttpClientFactory factory, InternalClientSettings identity) : IPremiumGrantSource
{
    private const string ClientName = "PlaybackGrants";
    private const string EntitlementsPath = "/internal/v1/identity/playback/entitlements";
    private const int MaximumSnapshotBytes = 8 * 1024 * 1024;
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(8);

    /// <summary>Registers a dedicated client in the HTTP owner process, separate from the Discord service provider.</summary>
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        var settings = InternalClientSettings.Read(configuration, InternalServiceNames.Playback, InternalServiceNames.Identity);
        services.AddHttpClient(ClientName, client =>
        {
            client.Timeout = RequestTimeout;
            client.MaxResponseContentBufferSize = MaximumSnapshotBytes;
        })
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
            .RedactLoggedHeaders(_ => true);
        services.AddSingleton<IPremiumGrantSource>(provider => new IdentityGrantSource(
            provider.GetRequiredService<IHttpClientFactory>(),
            settings
        ));
    }

    /// <inheritdoc />
    public async Task<PremiumGrantSnapshot> ReadAsync(CancellationToken cancellationToken)
    {
        using var client = factory.CreateClient(ClientName);
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(identity.BaseAddress, EntitlementsPath));
        request.Headers.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme,
            identity.CreateToken()
        );
        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var snapshot = await response.Content.ReadFromJsonAsync<GrantReply>(cancellationToken);

        if (snapshot?.Grants is null)
        {
            throw new InvalidDataException("Missing Identity grant snapshot.");
        }

        var grants = snapshot.Grants.Select(grant => (grant.Guild, grant.Expires))
            .ToArray();

        return new PremiumGrantSnapshot(snapshot.Captured, grants);
    }

    /// <summary>Represents the Identity entitlements response.</summary>
    private sealed record GrantReply([property: JsonRequired] DateTimeOffset Captured, Grant[] Grants);

    /// <summary>Describes a guild grant as encoded by Identity.</summary>
    private sealed record Grant([property: JsonRequired] ulong Guild, [property: JsonRequired] DateTimeOffset Expires);
}
