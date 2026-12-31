using System.Globalization;
using MelodiasMario.MobileGateway.Public.Realtime;
using MelodiasMario.MobileGateway.Public.Realtime.Listening;
using MelodiasMario.MobileGateway.Realtime.Publishing;
using Microsoft.AspNetCore.SignalR;

namespace MelodiasMario.MobileGateway.Realtime.Listening;

/// <summary>
/// Consumes playlist events from the playlist service and forwards them to connected mobile clients.
/// </summary>
/// <param name="client">The playlist realtime client.</param>
/// <param name="subscriptions">The playback subscriptions.</param>
/// <param name="identity">The identity client.</param>
/// <param name="hub">The SignalR hub context.</param>
public sealed class PlaylistEventConsumer(
    PlaylistRealtimeClient client,
    PlaybackSubscriptions subscriptions,
    IdentityClient identity,
    IHubContext<MobileUpdatesHub> hub)
{
    private const string AllPlaylists = "*";

    internal async Task<bool> DrainAsync(PlaybackCursor cursor, CancellationToken ct)
    {
        if (!subscriptions.HasSubscribers(cursor.GuildId, RealtimeTopic.Playlists))
        {
            return false;
        }

        var generation = Volatile.Read(ref cursor.PlaylistDemand);
        var page = await client.ReadAsync(cursor.GuildId, cursor.PlaylistVersion, ct);

        if (page.GuildId != cursor.GuildId || page.Head < 0 || page.Events is null)
        {
            throw new InvalidDataException("Invalid playlist stream.");
        }

        var initial = cursor.PlaylistVersion;
        var reset = !initial.HasValue || initial.Value > page.Head;

        if (!reset)
        {
            foreach (var item in page.Events)
            {
                if (item.Version != cursor.PlaylistVersion + 1 || item.Version > page.Head)
                {
                    reset = true;
                    break;
                }

                if (item.PlaylistId <= 0 || item.EventName is not (RealtimeCallbackNames.PlaylistCreated
                    or RealtimeCallbackNames.PlaylistUpdated or RealtimeCallbackNames.PlaylistDeleted
                    or RealtimeCallbackNames.PlaylistTracksChanged))
                {
                    throw new InvalidDataException("Invalid playlist event.");
                }

                await SendAsync(
                    cursor.GuildId,
                    item.EventName,
                    item.PlaylistId.ToString(CultureInfo.InvariantCulture),
                    item.Version,
                    item.OriginOperationId,
                    ct
                );

                cursor.PlaylistVersion = item.Version;
            }

            if (!reset && cursor.PlaylistVersion < page.Head)
            {
                if (page.Events.Length > 0)
                {
                    return true;
                }

                reset = true;
            }
        }

        // Initial subscription, missed retention window, database restore or another device joined.
        if (reset || cursor.PlaylistGeneration != generation)
        {
            await SendAsync(
                cursor.GuildId,
                RealtimeCallbackNames.PlaylistUpdated,
                AllPlaylists,
                page.Head,
                originOperationId: null,
                ct
            );

            cursor.PlaylistVersion = page.Head;
            cursor.PlaylistGeneration = generation;
        }

        return false;
    }

    /// <summary>Forwards the origin on playlist mutations. Wildcard baselines have no originating command.</summary>
    private async Task SendAsync(
        ulong guildId,
        string eventName,
        string playlistId,
        long version,
        string? originOperationId,
        CancellationToken ct
    )
    {
        var payload = new
        {
            guildId = guildId.ToString(CultureInfo.InvariantCulture),
            eventName,
            playlistId,
            version,
            originOperationId
        };

        if (RealtimeMetrics.Enabled)
        {
            RealtimeMetrics.Record(RealtimeTopic.Playlists, eventName, payload,
                subscriptions.ConnectionCount(guildId, RealtimeTopic.Playlists));
        }

        foreach (var userId in subscriptions.Subscribers(guildId, RealtimeTopic.Playlists))
        {
            if (userId == 0 || await identity.CheckGuildAccessAsync(userId, guildId, ct) != GuildAccessStatus.Allowed)
            {
                continue;
            }

            var group = MobileUpdateGroups.UserGuild(guildId, userId, RealtimeTopic.Playlists);

            await hub.Clients.Group(group).SendAsync(eventName, payload, ct);
        }
    }
}
