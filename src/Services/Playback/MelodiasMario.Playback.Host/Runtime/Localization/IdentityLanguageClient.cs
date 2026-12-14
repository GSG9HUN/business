using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playback.Host.Discord.Common.Errors;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Features.Guilds;
using MelodiasMario.Playback.Infrastructure.Clients;

namespace MelodiasMario.Playback.Host.Runtime.Localization;

/// <summary>Refreshes the single Discord host cache after guild availability and acknowledged owner writes.</summary>
public sealed class IdentityLanguageClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly InternalClientSettings _identitySettings;
    private readonly LocalizationService _localizationService;
    private readonly SemaphoreSlim _languageGate = new(1, 1);

    public IdentityLanguageClient(
        IHttpClientFactory httpClientFactory,
        InternalClientSettings identitySettings,
        LocalizationService localizationService)
    {
        _httpClientFactory = httpClientFactory;
        _identitySettings = identitySettings;
        _localizationService = localizationService;
    }

    public Task LoadAsync(ulong guildId, CancellationToken cancellationToken)
    {
        return SynchronizeAsync(guildId, null, null, cancellationToken);
    }

    public Task SaveAsync(ulong guildId, ulong userId, string language, CancellationToken cancellationToken)
    {
        return SynchronizeAsync(guildId, new InternalActor(userId, guildId), language, cancellationToken);
    }

    private async Task SynchronizeAsync(
        ulong guildId,
        InternalActor? actor,
        string? language,
        CancellationToken cancellationToken)
    {
        await _languageGate.WaitAsync(cancellationToken);

        try
        {
            using var client = _httpClientFactory.CreateClient(IdentityClientRegistration.ClientName);
            client.BaseAddress = _identitySettings.BaseAddress;
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _identitySettings.CreateToken(actor));
            var path = $"/internal/v1/identity/playback/{guildId}";
            using var response = language is null
                ? await client.PostAsync(path + "/available", null, cancellationToken)
                : await client.PutAsJsonAsync(path + "/language", new GuildLanguageChange(language), cancellationToken);
            response.EnsureSuccessStatusCode();
            var reply = await response.Content.ReadFromJsonAsync<IdentityReply<string>>(cancellationToken);

            if (!LanguageCode.TryNormalize(reply?.Value, out var normalized))
            {
                throw new JsonException("Invalid owner language.");
            }

            _localizationService.ApplyOwnerLanguage(guildId, normalized);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested
            && error is HttpRequestException or JsonException or TaskCanceledException or NotSupportedException)
        {
            throw new LocalizationException(language ?? "unknown", "Identity language synchronization failed.", error);
        }
        finally
        {
            _languageGate.Release();
        }
    }
}
