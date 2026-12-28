using System.Net.Http.Headers;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.Playback.Infrastructure.Clients;

namespace MelodiasMario.Playback.Host.Discord.Features.Guilds.Membership;

/// <summary>Only the signed Playback service can publish a verified roster to Identity.</summary>
internal sealed class IdentityMembershipClient(IHttpClientFactory factory, InternalClientSettings settings)
{
    private const string Root = "/internal/v1/identity/playback/memberships";

    public async Task<ulong[]> ActiveGuildsAsync(CancellationToken ct)
    {
        using var client = CreateClient();
        return await client.GetFromJsonAsync<ulong[]>(Root, ct)
            ?? throw new InvalidDataException("Missing Identity guild inventory.");
    }

    public async Task<long> BeginAsync(ulong guildId, CancellationToken ct)
    {
        using var client = CreateClient();
        using var response = await client.PostAsync($"{Root}/{guildId}/begin", null, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<long>(ct);
    }

    public async Task CommitAsync(ulong guildId, long generation, GuildMembershipSnapshot? snapshot, CancellationToken ct)
    {
        using var client = CreateClient();
        var url = $"{Root}/{guildId}/{generation}";
        using var response = snapshot is null
            ? await client.DeleteAsync(url, ct)
            : await client.PutAsJsonAsync(url, snapshot, ct);
        response.EnsureSuccessStatusCode();
    }

    private HttpClient CreateClient()
    {
        var client = factory.CreateClient(IdentityClientRegistration.ClientName);
        client.BaseAddress = settings.BaseAddress;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.CreateToken());
        return client;
    }
}
