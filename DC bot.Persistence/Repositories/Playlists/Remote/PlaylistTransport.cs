using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playback.Core.PlaylistIntegration;
using MelodiasMario.Playback.Infrastructure.Clients;

namespace DC_bot.Repositories.Playlists.Remote;

internal sealed class PlaylistTransport(IHttpClientFactory clients, InternalClientSettings mobile, InternalClientSettings? discord)
    : IPlaylistClient
{
    private InternalClientSettings Settings => PlaylistDelegation.Current.Mobile ? mobile
        : discord ?? throw new InvalidOperationException("Discord delegation is unavailable on the mobile API.");

    public async Task<SnapshotSaveResult> CreateAsync(QueueSnapshot snapshot, CancellationToken cancellationToken)
    {
        CheckActor(snapshot.UserId, snapshot.GuildId);
        using var client = clients.CreateClient("playlist-owner");
        return await new PlaylistServiceClient(client, Settings).CreateAsync(snapshot, cancellationToken);
    }

    public async Task<OrderedPlaylist?> ReadAsync(PlaylistSelection selection, CancellationToken cancellationToken)
    {
        CheckActor(selection.UserId, selection.GuildId);
        using var client = clients.CreateClient("playlist-owner");
        return await new PlaylistServiceClient(client, Settings).ReadAsync(selection, cancellationToken);
    }

    private static void CheckActor(ulong userId, ulong guildId)
    {
        var actor = PlaylistDelegation.Current;
        actor.RequireGuild(guildId);

        if (actor.UserId != userId)
        {
            throw new InvalidOperationException("Playlist delegation does not match the user.");
        }
    }

    internal async Task<T> RequiredAsync<T>(ulong guild, HttpMethod method, string path, object? body, CancellationToken ct) where T : class
    {
        return await SendAsync<T>(guild, method, path, body, ct) ?? throw new InvalidDataException("Missing playlist response.");
    }

    internal async Task<T?> SendAsync<T>(ulong? guild, HttpMethod method, string path, object? body, CancellationToken ct,
        HttpStatusCode? absent = null) where T : class
    {
        var actor = PlaylistDelegation.Current;
        var settings = Settings;
        string token;

        if (guild is ulong id)
        {
            actor.RequireGuild(id);
            path = $"/internal/v1/guilds/{id}/playlists{path}";
            token = settings.CreateToken(new InternalActor(actor.UserId, id));
        }
        else
        {
            if (discord is not null || !actor.Mobile || method != HttpMethod.Get)
            {
                throw new InvalidOperationException("Only the mobile API can resolve an unscoped playlist ID.");
            }

            token = settings.CreateToken(subject: actor.UserId);
        }

        using var request = new HttpRequestMessage(method, new Uri(settings.BaseAddress, path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        using var client = clients.CreateClient("playlist-owner");
        using var response = await client.SendAsync(request, ct);

        if (response.StatusCode == absent)
        {
            return null;
        }

        if (response.StatusCode == HttpStatusCode.Forbidden
            && response.Headers.TryGetValues("X-Playlist-Denial", out var reasons) && reasons.Contains("PremiumRequired"))
        {
            throw new PlaylistPremiumRequiredException();
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw new InvalidDataException("Empty playlist response.");
    }
}
