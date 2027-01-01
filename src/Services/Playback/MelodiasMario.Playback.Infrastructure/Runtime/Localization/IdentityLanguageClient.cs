using System.Text.Json;
using MelodiasMario.Playback.Host.Discord.Common.Errors;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Features.Guilds;
using MelodiasMario.Playback.Infrastructure.Clients;

namespace MelodiasMario.Playback.Host.Runtime.Localization;

/// <summary>Refreshes the single Discord host cache after guild availability and acknowledged owner writes.</summary>
public sealed class IdentityLanguageClient(IdentityLanguageTransport transport, LocalizationService localizationService)
{
    private const string UnknownLanguage = "unknown";

    private readonly SemaphoreSlim _languageGate = new(1, 1);

    /// <summary>Applies the owner language when the guild becomes available.</summary>
    public Task LoadAsync(ulong guildId, CancellationToken cancellationToken)
    {
        return SynchronizeAsync(guildId, userId: null, language: null, cancellationToken);
    }

    /// <summary>Applies the acknowledged language after a delegated write.</summary>
    public Task SaveAsync(ulong guildId, ulong userId, string language, CancellationToken cancellationToken)
    {
        return SynchronizeAsync(guildId, userId, language, cancellationToken);
    }

    /// <summary>Serializes owner requests and local cache updates to avoid reordering.</summary>
    private async Task SynchronizeAsync(ulong guildId, ulong? userId, string? language, CancellationToken cancellationToken)
    {
        await _languageGate.WaitAsync(cancellationToken);

        try
        {
            var ownerLanguage = await transport.SynchronizeAsync(guildId, userId, language, cancellationToken);

            if (!LanguageCode.TryNormalize(ownerLanguage, out var normalized))
            {
                throw new JsonException("Invalid owner language.");
            }

            localizationService.ApplyOwnerLanguage(guildId, normalized);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested
            && error is HttpRequestException or JsonException or TaskCanceledException or NotSupportedException)
        {
            throw new LocalizationException(language ?? UnknownLanguage, "Identity language synchronization failed.", error);
        }
        finally
        {
            _languageGate.Release();
        }
    }
}
