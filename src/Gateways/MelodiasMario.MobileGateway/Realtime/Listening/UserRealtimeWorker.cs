using MelodiasMario.Identity.Contracts.Realtime;
using MelodiasMario.MobileGateway.Public.Realtime;
using MelodiasMario.MobileGateway.Public.Realtime.Listening;
using MelodiasMario.MobileGateway.Realtime.Publishing;
using Microsoft.AspNetCore.SignalR;

namespace MelodiasMario.MobileGateway.Realtime.Listening;

/// <summary>
/// Represents a background service that observes real-time changes in user favorites and guilds, publishing updates to connected clients via SignalR.
/// </summary>
/// <param name="subscriptions">The user realtime subscriptions.</param>
/// <param name="userRealtimeClient">The user realtime client.</param>
/// <param name="hubContext">The SignalR hub context.</param>
/// <param name="logger">The logger instance.</param>
public sealed class UserRealtimeWorker(
    UserRealtimeSubscriptions subscriptions,
    UserRealtimeClient userRealtimeClient,
    IHubContext<MobileUpdatesHub> hubContext,
    ILogger<UserRealtimeWorker> logger) : BackgroundService
{
    private const int BatchSize = 250;

    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(5);

    private readonly Dictionary<ulong, long> _favoriteVersions = new();

    private readonly Dictionary<ulong, GuildRealtimeRevision> _guildVersions = new();

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(RefreshInterval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var favorites = subscriptions.ActiveUsers(RealtimeTopic.Favorites);
            var guilds = subscriptions.ActiveUsers(RealtimeTopic.Guilds);
            RemoveInactiveUsers(favorites, guilds);

            foreach (var batch in favorites.Chunk(BatchSize))
            {
                await ObserveFavoritesAsync(batch, stoppingToken);
            }

            foreach (var batch in guilds.Chunk(BatchSize))
            {
                await ObserveGuildsAsync(batch, stoppingToken);
            }
        }
    }

    private async Task ObserveFavoritesAsync(ulong[] userIds, CancellationToken cancellationToken)
    {
        try
        {
            var revisions = await userRealtimeClient.GetFavoriteRevisionsAsync(userIds, cancellationToken);

            foreach (var userId in userIds)
            {
                if (!revisions.TryGetValue(userId, out var version))
                {
                    continue;
                }

                var hasPrevious = _favoriteVersions.TryGetValue(userId, out var previousVersion);
                if (!hasPrevious || previousVersion != version)
                {
                    await PublishAsync(userId, RealtimeCallbackNames.FavoritesChanged, cancellationToken, reset: !hasPrevious);
                }

                _favoriteVersions[userId] = version;
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Failed to synchronize favorite revisions.");
        }
    }

    private async Task ObserveGuildsAsync(ulong[] userIds, CancellationToken cancellationToken)
    {
        try
        {
            var revisions = await userRealtimeClient.GetGuildRevisionsAsync(userIds, cancellationToken);

            foreach (var userId in userIds)
            {
                if (!revisions.TryGetValue(userId, out var current))
                {
                    continue;
                }

                var hasPrevious = _guildVersions.TryGetValue(userId, out var previous);

                var callback = GuildChange(previous, current);
                if (callback is not null)
                {
                    await PublishAsync(userId, callback, cancellationToken, reset: !hasPrevious);
                }

                _guildVersions[userId] = current;
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Failed to synchronize guild revisions.");
        }
    }

    // All three events invalidate the same list. Send one notification per revision batch.
    internal static string? GuildChange(GuildRealtimeRevision? previous, GuildRealtimeRevision current) =>
        previous switch
        {
            null => RealtimeCallbackNames.GuildListChanged,
            _ when previous.MembershipVersion != current.MembershipVersion => RealtimeCallbackNames.GuildMembershipChanged,
            _ when previous.Version != current.Version => RealtimeCallbackNames.GuildListChanged,
            _ when previous.ActivePremiumGuilds != current.ActivePremiumGuilds => RealtimeCallbackNames.GuildAccessChanged,
            _ => null
        };

    private Task PublishAsync(ulong userId, string eventName, CancellationToken cancellationToken, bool reset = false)
    {
        var topic = eventName == RealtimeCallbackNames.FavoritesChanged ? RealtimeTopic.Favorites : RealtimeTopic.Guilds;
        var payload = new
        {
            EventName = eventName,
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            Reset = reset
        };
        if (RealtimeMetrics.Enabled)
        {
            RealtimeMetrics.Record(topic, eventName, payload, subscriptions.ConnectionCount(userId, topic));
        }

        return hubContext.Clients.Group(MobileUpdateGroups.User(userId, topic))
            .SendAsync(eventName, payload, cancellationToken);
    }

    private void RemoveInactiveUsers(ulong[] favorites, ulong[] guilds)
    {
        var activeUserIds = favorites.ToHashSet();

        foreach (var userId in _favoriteVersions.Keys.ToArray())
        {
            if (!activeUserIds.Contains(userId))
            {
                _favoriteVersions.Remove(userId);
            }
        }

        activeUserIds = guilds.ToHashSet();
        foreach (var userId in _guildVersions.Keys.ToArray())
        {
            if (!activeUserIds.Contains(userId))
            {
                _guildVersions.Remove(userId);
            }
        }
    }
}
