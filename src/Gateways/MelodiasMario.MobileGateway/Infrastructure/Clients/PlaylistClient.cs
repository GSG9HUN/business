using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.MobileGateway.Clients.Constants;
using MelodiasMario.MobileGateway.Core.Playlists;
using MelodiasMario.MobileGateway.Core.Playlists.Models;
using MelodiasMario.MobileGateway.Handlers;
using MelodiasMario.Playlists.Contracts.Catalog;
using MelodiasMario.Playlists.Contracts.Catalog.Constants;
using MelodiasMario.Playlists.Contracts.CreatePlaylistSnapshot;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using GatewayConstants = MelodiasMario.MobileGateway.Constants.AppConstants;
using HttpConstants = MelodiasMario.InternalHttp.Constants.AppConstants;

namespace MelodiasMario.MobileGateway.Clients;

/// <summary>Signs owner-scoped catalog requests and validates replies before returning them to the gateway.</summary>
public sealed class PlaylistClient(
    IHttpClientFactory factory,
    IConfiguration configuration,
    IHttpContextAccessor accessor
) : IPlaylistCatalog
{
    private const string CatalogRoute = "playlists";
    private const string TrackQueryRoute = "/tracks/query";
    private const string SnapshotRoute = "playlist-snapshots";
    private const string ArtworkRoute = "/artwork";
    private const string NameRoute = "/name";
    private const string TracksRoute = "/tracks/";

    private readonly InternalClientSettings settings = InternalClientSettings.Read(
        configuration,
        InternalServiceNames.MobileGateway,
        InternalServiceNames.Playlists
    );

    public async Task<PlaylistMetadata?> MetadataAsync(long id, CancellationToken ct)
    {
        try
        {
            var item = await SendAsync<PlaylistMetadata>(null, HttpMethod.Get, $"{CatalogRoute}/{id}/metadata", null, ct);
            return item.Id == id && item.GuildId != HttpConstants.InvalidId ? item : throw new JsonException();
        }
        catch (HttpRequestException error) when (error.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<PlaylistSummary>> ListAsync(ulong guildId, CancellationToken ct)
    {
        var items = await SendAsync<PlaylistSummary[]>(guildId, HttpMethod.Get, CatalogRoute, null, ct);
        return items.All(x => x.GuildId == guildId) ? items : throw new JsonException();
    }

    public async Task<PlaylistTrack[]> TracksAsync(ulong guildId, long[] ids, CancellationToken ct)
    {
        if (ids.Length == 0)
        {
            return [];
        }
        var rows = await SendAsync<PlaylistTrack[]>(guildId, HttpMethod.Post, CatalogRoute + TrackQueryRoute, ids, ct);
        var allowed = ids.ToHashSet();
        return rows.All(x => allowed.Contains(x.PlaylistId)) ? rows.OrderBy(x => x.OrderNumber).ToArray() : throw new JsonException();
    }

    public Task<PlaylistWriteReply> CreateAsync(ulong guildId, string name, CancellationToken ct) =>
        SendAsync<PlaylistWriteReply>(guildId, HttpMethod.Post, CatalogRoute, new CreatePlaylistRequest(name), ct);

    /// <summary>Updates the artwork of an authorized playlist.</summary>
    internal Task<string> SetArtworkAsync(PlaylistMetadata target, string? artworkUri, CancellationToken cancellationToken) =>
        MutateAsync(target, HttpMethod.Put, ArtworkRoute, new ArtworkRequest(artworkUri), cancellationToken);

    /// <summary>Renames the selected playlist without an expected-name precondition.</summary>
    internal Task<string> RenameAsync(PlaylistMetadata target, string name, CancellationToken cancellationToken) =>
        MutateAsync(target, HttpMethod.Put, NameRoute, new RenamePlaylistRequest(name, ExpectedName: null), cancellationToken);

    /// <summary>Deletes an authorized playlist by identifier.</summary>
    internal Task<string> DeleteAsync(PlaylistMetadata target, CancellationToken cancellationToken) =>
        MutateAsync(target, HttpMethod.Delete, string.Empty, body: null, cancellationToken);

    /// <summary>Removes the track at the supplied owner position.</summary>
    internal Task<string> RemoveTrackAsync(PlaylistMetadata target, int trackNumber, CancellationToken cancellationToken) =>
        MutateAsync(target, HttpMethod.Delete, TracksRoute + trackNumber, body: null, cancellationToken);

    public async Task<string> MutateAsync(PlaylistMetadata target, HttpMethod method, string path, object? body, CancellationToken ct) =>
        (await SendAsync<PlaylistWriteReply>(target.GuildId, method, $"{CatalogRoute}/{target.Id}{path}", body, ct)).Status;

    /// <summary>Retains the existing capture-based entry point for callers using owner contracts.</summary>
    public Task<CreateSnapshotResponse> SaveAsync(ulong guildId, string key, string name, CapturedItem[] items, CancellationToken ct)
    {
        var tracks = items.Select(item => new SnapshotItem(item.Id, item.Identifier, item.Url))
            .ToArray();

        return WriteSnapshotAsync(guildId, new CreatePlaylistSnapshotContract(key, name, tracks), ct);
    }

    /// <inheritdoc />
    public async Task<(long? PlaylistId, string? ErrorCode)> SaveSnapshotAsync(
        ulong guildId,
        string requestId,
        string name,
        IReadOnlyList<QueueOccurrence> occurrences,
        CancellationToken cancellationToken
    )
    {
        var tracks = occurrences.Select(item => new SnapshotItem(item.Id, item.Identifier, item.Url))
            .ToArray();
        var snapshot = new CreatePlaylistSnapshotContract(requestId, name, tracks);
        var reply = await WriteSnapshotAsync(guildId, snapshot, cancellationToken);
        return (reply.PlaylistId, reply.ErrorCode);
    }

    /// <summary>Accepts either a positive identifier or a failure code, never both.</summary>
    private async Task<CreateSnapshotResponse> WriteSnapshotAsync(
        ulong guildId,
        CreatePlaylistSnapshotContract snapshot,
        CancellationToken cancellationToken
    )
    {
        var reply = await SendAsync<CreateSnapshotResponse>(guildId, HttpMethod.Post, SnapshotRoute, snapshot, cancellationToken);

        if (reply.PlaylistId is >= GatewayConstants.MinimumPlaylistId && reply.ErrorCode is null
            || reply.PlaylistId is null && !string.IsNullOrEmpty(reply.ErrorCode))
        {
            return reply;
        }

        throw new JsonException();
    }

    private async Task<T> SendAsync<T>(ulong? guildId, HttpMethod method, string path, object? body, CancellationToken ct)
    {
        if (!ApiUserContext.TryGetDiscordUserId(accessor.HttpContext!, out var user))
        {
            throw new BadHttpRequestException("Missing subject.", StatusCodes.Status401Unauthorized);
        }
        var token = guildId is ulong guild
            ? settings.CreateToken(new InternalActor(user, guild)) : settings.CreateToken(subject: user);
        var prefix = guildId.HasValue ? $"guilds/{guildId}/" : "";
        using var request = new HttpRequestMessage(method, new Uri(settings.BaseAddress, OwnerRoutes.Root + prefix + path));
        request.Headers.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme,
            token
        );
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }
        using var client = factory.CreateClient(InternalServiceNames.Playlists);
        using var response = await client.SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.Forbidden
            && response.Headers.TryGetValues(PlaylistAdmissionHeaders.Denial, out var reasons)
            && reasons.Contains(PlaylistAdmissionHeaders.PremiumRequired))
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
