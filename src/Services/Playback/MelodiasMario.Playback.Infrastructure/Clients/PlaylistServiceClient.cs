using System.Collections.Immutable;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playback.Core.PlaylistIntegration;
using MelodiasMario.Playlists.Contracts.CreatePlaylistSnapshot;
using MelodiasMario.Playlists.Contracts.PlaylistTrackSnapshot;

namespace MelodiasMario.Playback.Infrastructure.Clients;

/// <summary>Retries one ambiguous create with the same immutable payload and a fresh delegated token.</summary>
public sealed class PlaylistServiceClient(HttpClient httpClient, InternalClientSettings settings) : IPlaylistClient
{
    public async Task<SnapshotSaveResult> CreateAsync(QueueSnapshot snapshot, CancellationToken cancellationToken)
    {
        var payload = new CreatePlaylistSnapshotContract(snapshot.RequestId, snapshot.Name, snapshot.Tracks
            .Select(track => new SnapshotItem(track.OccurrenceId, track.Identifier, track.Url)).ToArray());

        for (var attempt = 0; ; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                using var request = Request(HttpMethod.Post, snapshot.GuildId, snapshot.UserId, "");
                request.Content = JsonContent.Create(payload);
                using var response = await httpClient.SendAsync(request, cancellationToken);

                if (response.StatusCode is not (HttpStatusCode.Created or HttpStatusCode.BadRequest or HttpStatusCode.Conflict))
                {
                    response.EnsureSuccessStatusCode();
                    throw new InvalidDataException("Unexpected playlist snapshot status.");
                }

                var result = await response.Content.ReadFromJsonAsync<CreateSnapshotResponse>(cancellationToken)
                    ?? throw new InvalidDataException("Missing playlist snapshot result.");

                if (response.StatusCode == HttpStatusCode.Created
                    ? result.PlaylistId is not > 0 || result.ErrorCode is not null
                    : result.PlaylistId is not null || string.IsNullOrEmpty(result.ErrorCode))
                {
                    throw new InvalidDataException("Inconsistent playlist snapshot result.");
                }

                return new SnapshotSaveResult(result.PlaylistId, result.ErrorCode);
            }
            catch (Exception exception) when (attempt == 0 && !cancellationToken.IsCancellationRequested
                && (exception is OperationCanceledException or TimeoutException
                    or HttpRequestException
                {
                    StatusCode: null or HttpStatusCode.BadGateway
                        or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout
                }))
            {
                // A lost response can follow a committed write. Do not recapture the queue.
            }
        }
    }

    public async Task<OrderedPlaylist?> ReadAsync(PlaylistSelection selection, CancellationToken cancellationToken)
    {
        var query = selection.PlaylistId is long id
            ? $"?playlistId={id}"
            : $"?name={Uri.EscapeDataString(selection.Name ?? string.Empty)}";
        using var request = Request(HttpMethod.Get, selection.GuildId, selection.UserId, query);
        using var response = await httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var playlist = await response.Content.ReadFromJsonAsync<PlaylistTrackSnapshotContract>(cancellationToken)
            ?? throw new InvalidDataException("Missing ordered playlist.");

        return new OrderedPlaylist(playlist.GuildId, playlist.PlaylistId, playlist.Name,
            playlist.Tracks.Select(track => new OrderedTrack(track.OrderNumber, track.Source,
                track.Identifier, track.Url)).ToImmutableArray());
    }

    private HttpRequestMessage Request(HttpMethod method, ulong guildId, ulong userId, string query)
    {
        var address = new Uri(settings.BaseAddress, $"/internal/v1/guilds/{guildId}/playlist-snapshots{query}");
        var request = new HttpRequestMessage(method, address);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.CreateToken(new InternalActor(userId, guildId)));
        request.Headers.Add("X-Correlation-Id", Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N"));

        return request;
    }
}
