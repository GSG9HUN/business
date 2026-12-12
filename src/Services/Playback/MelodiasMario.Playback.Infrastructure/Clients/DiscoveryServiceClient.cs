using System.Net.Http.Headers;
using System.Net.Http.Json;
using MelodiasMario.Discovery.Contracts.Search;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.Playback.Core.Discovery;

namespace MelodiasMario.Playback.Infrastructure.Clients;

/// <summary>Delegate the Discord user alone. An ambiguous write is never retried against local storage.</summary>
public sealed class DiscoveryServiceClient(IHttpClientFactory httpClientFactory, InternalClientSettings settings) : ISearchPickerClient
{
    public async Task<bool> ConfigurePickerAsync(ulong userId, bool? enabled, CancellationToken cancellationToken)
    {
        using var client = httpClientFactory.CreateClient("discovery-picker");
        using var request = new HttpRequestMessage(enabled.HasValue ? HttpMethod.Put : HttpMethod.Get,
            new Uri(settings.BaseAddress, "/internal/v1/me/search-picker"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.CreateToken(subject: userId));

        if (enabled.HasValue)
        {
            request.Content = JsonContent.Create(new SearchPickerSetting(enabled.Value));
        }

        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<SearchPickerSetting>(cancellationToken);

        if (result is null || (enabled.HasValue && enabled != result.Enabled))
        {
            throw new InvalidDataException("Invalid Discovery picker response.");
        }

        return result.Enabled;
    }
}
