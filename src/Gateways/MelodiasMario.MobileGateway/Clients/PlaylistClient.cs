using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.MobileGateway.Handlers;
using MelodiasMario.Playlists.Contracts.Catalog;
using MelodiasMario.Playlists.Contracts.CreatePlaylistSnapshot;

namespace MelodiasMario.MobileGateway.Clients;

public sealed class PlaylistClient(IHttpClientFactory factory, IConfiguration configuration, IHttpContextAccessor accessor)
{
    private readonly InternalClientSettings settings = InternalClientSettings.Read(configuration, "mobile-gateway", "playlists");

    public async Task<PlaylistMetadata?> MetadataAsync(long id, CancellationToken ct)
    {
        try
        {
            var item = await SendAsync<PlaylistMetadata>(null, HttpMethod.Get, $"playlists/{id}/metadata", null, ct);
            return item.Id == id && item.GuildId != 0 ? item : throw new JsonException();
        }
        catch (HttpRequestException error) when (error.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<PlaylistSummary>> ListAsync(ulong guildId, CancellationToken ct)
    {
        var items = await SendAsync<PlaylistSummary[]>(guildId, HttpMethod.Get, "playlists", null, ct);
        return items.All(x => x.GuildId == guildId) ? items : throw new JsonException();
    }

    public async Task<PlaylistTrack[]> TracksAsync(ulong guildId, long[] ids, CancellationToken ct)
    {
        if (ids.Length == 0)
        {
            return [];
        }
        var rows = await SendAsync<PlaylistTrack[]>(guildId, HttpMethod.Post, "playlists/tracks/query", ids, ct);
        var allowed = ids.ToHashSet();
        return rows.All(x => allowed.Contains(x.PlaylistId)) ? rows.OrderBy(x => x.OrderNumber).ToArray() : throw new JsonException();
    }

    public Task<PlaylistWriteReply> CreateAsync(ulong guildId, string name, CancellationToken ct) =>
        SendAsync<PlaylistWriteReply>(guildId, HttpMethod.Post, "playlists", new CreatePlaylistRequest(name), ct);

    public async Task<string> MutateAsync(PlaylistMetadata target, HttpMethod method, string path, object? body, CancellationToken ct) =>
        (await SendAsync<PlaylistWriteReply>(target.GuildId, method, $"playlists/{target.Id}{path}", body, ct)).Status;

    public async Task<CreateSnapshotResponse> SaveAsync(ulong guildId, string key, string name, CapturedItem[] items, CancellationToken ct)
    {
        var snapshot = new CreatePlaylistSnapshotContract(key, name,
            items.Select(x => new SnapshotItem(x.Id, x.Identifier, x.Url)).ToArray());
        var reply = await SendAsync<CreateSnapshotResponse>(guildId, HttpMethod.Post, "playlist-snapshots", snapshot, ct);
        return reply.PlaylistId is > 0 && reply.ErrorCode is null || reply.PlaylistId is null && !string.IsNullOrEmpty(reply.ErrorCode)
            ? reply : throw new JsonException();
    }

    private async Task<T> SendAsync<T>(ulong? guildId, HttpMethod method, string path, object? body, CancellationToken ct)
    {
        if (!ApiUserContext.TryGetDiscordUserId(accessor.HttpContext!, out var user))
        {
            throw new BadHttpRequestException("Missing subject.", 401);
        }
        var token = guildId is ulong guild
            ? settings.CreateToken(new InternalActor(user, guild)) : settings.CreateToken(subject: user);
        var prefix = guildId.HasValue ? $"guilds/{guildId}/" : "";
        using var request = new HttpRequestMessage(method, new Uri(settings.BaseAddress, "/internal/v1/" + prefix + path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }
        using var client = factory.CreateClient("playlists");
        using var response = await client.SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.Forbidden
            && response.Headers.TryGetValues("X-Playlist-Denial", out var reasons) && reasons.Contains("PremiumRequired"))
        {
            throw new PlaylistPremiumRequiredException();
        }
        if (body is not CreatePlaylistSnapshotContract || response.StatusCode is not (HttpStatusCode.BadRequest or HttpStatusCode.Conflict))
        {
            response.EnsureSuccessStatusCode();
        }
        return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw new JsonException();
    }
}

internal sealed class PlaylistPremiumRequiredException : Exception;
