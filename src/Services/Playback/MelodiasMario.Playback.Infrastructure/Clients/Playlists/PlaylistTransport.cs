using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.PlaylistIntegration;

namespace MelodiasMario.Playback.Infrastructure.Clients.Playlists;

/// <summary>Forwards delegated playlist requests and the current mobile write origin.</summary>
internal sealed class PlaylistTransport(IHttpClientFactory clients, InternalClientSettings mobile, InternalClientSettings discord)
    : IPlaylistClient
{
    private InternalClientSettings Settings => PlaylistDelegation.Current.Mobile ? mobile : discord;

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

    /// <summary>Forwards command origins for playlist writes within the current guild.</summary>
    internal async Task<T?> SendAsync<T>(ulong guild, HttpMethod method, string path, object? body, CancellationToken ct,
        HttpStatusCode? absent = null) where T : class
    {
        var actor = PlaylistDelegation.Current;
        var settings = Settings;
        actor.RequireGuild(guild);
        path = $"/internal/v1/guilds/{guild}/playlists{path}";
        var token = settings.CreateToken(new InternalActor(actor.UserId, guild));

        using var request = new HttpRequestMessage(method, new Uri(settings.BaseAddress, path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        if (method != HttpMethod.Get && CommandEventScope.OriginFor(guild) is { } operationId)
        {
            request.Headers.Add(OperationHeader.Name, operationId);
        }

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
