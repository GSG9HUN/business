using System.Net.Http.Headers;
using System.Net.Http.Json;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.InternalHttp.Clients;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace MelodiasMario.Playback.Infrastructure.Clients;

/// <summary>Only the signed Playback service can publish a verified roster to Identity.</summary>
public sealed class IdentityMembershipClient(IHttpClientFactory factory, InternalClientSettings settings)
{
    private const string Root = "/internal/v1/identity/playback/memberships";

    /// <summary>Reads the inventory for reconciliation after Discord READY.</summary>
    public async Task<ulong[]> ActiveGuildsAsync(CancellationToken ct)
    {
        using var client = CreateClient();
        return await client.GetFromJsonAsync<ulong[]>(Root, ct)
            ?? throw new InvalidDataException("Missing Identity guild inventory.");
    }

    /// <summary>Reserves a roster generation for one guild.</summary>
    public async Task<long> BeginAsync(ulong guildId, CancellationToken ct)
    {
        using var client = CreateClient();
        using var response = await client.PostAsync($"{Root}/{guildId}/begin", null, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<long>(ct);
    }

    /// <summary>Publishes the reserved roster or removes the guild when its snapshot is absent.</summary>
    public async Task CommitAsync(ulong guildId, long generation, GuildMembershipSnapshot? snapshot, CancellationToken ct)
    {
        using var client = CreateClient();
        var url = $"{Root}/{guildId}/{generation}";
        using var response = snapshot is null
            ? await client.DeleteAsync(url, ct)
            : await client.PutAsJsonAsync(url, snapshot, ct);
        response.EnsureSuccessStatusCode();
    }

    /// <summary>Creates a signed service client without actor delegation.</summary>
    private HttpClient CreateClient()
    {
        var client = factory.CreateClient(IdentityClientRegistration.ClientName);
        client.BaseAddress = settings.BaseAddress;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme,
            settings.CreateToken()
        );
        return client;
    }
}
