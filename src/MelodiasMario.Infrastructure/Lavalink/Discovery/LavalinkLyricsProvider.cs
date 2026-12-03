using System.Net;
using System.Text.Json;
using MelodiasMario.Application.Discovery.Models;
using MelodiasMario.Application.Discovery.Ports;

namespace MelodiasMario.Infrastructure.Lavalink.Discovery;

/// <summary>Retains the bot's authenticated named-client lyrics transport and its unavailable-status handling.</summary>
/// <param name="clients">Creates the existing authenticated MusicDiscovery client.</param>
public sealed class LavalinkLyricsProvider(IHttpClientFactory clients) : ILyricsProvider
{
    private const string ClientName = "MusicDiscovery";
    private const string LyricsRoute = "v4/lyrics?track=";

    /// <inheritdoc />
    public async Task<LyricsDocument?> GetAsync(string trackIdentifier, CancellationToken cancellationToken)
    {
        using var client = clients.CreateClient(ClientName);
        using var response = await client.GetAsync(LyricsRoute + Uri.EscapeDataString(trackIdentifier), cancellationToken);

        if (response.StatusCode is HttpStatusCode.NoContent or HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        return DiscoveryLyricsMapper.Map(document.RootElement);
    }
}
