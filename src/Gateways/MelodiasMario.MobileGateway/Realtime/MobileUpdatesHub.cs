using System.Security.Claims;
using MelodiasMario.MobileGateway.Public.Realtime;
using MelodiasMario.MobileGateway.Public.Realtime.Listening;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace MelodiasMario.MobileGateway.Realtime;

/// <summary>
/// Represents a SignalR hub for handling mobile updates, allowing clients to join and leave guilds and user updates, and managing playback subscriptions.
/// </summary>
/// <param name="subscriptions">The playback subscriptions manager.</param>
/// <param name="userRealtimeSubscriptions">The user realtime subscriptions manager.</param>
/// <param name="bridge">The playback command bridge.</param>
/// <param name="identity">The identity client.</param>
[Authorize]
public sealed class MobileUpdatesHub(PlaybackSubscriptions subscriptions, UserRealtimeSubscriptions userRealtimeSubscriptions, IPlaybackCommandBridge bridge, IdentityClient identity) : Hub
{
    private const string TopicKey = "mobile.topics";
    private const string GuildKey = "mobile.guilds";
    private const string AccountKey = "mobile.account";

    // SignalR creates a hub instance per invocation. Items belongs to the authenticated connection.
    private HashSet<ulong> JoinedGuilds
    {
        get
        {
            if (Context.Items.TryGetValue(GuildKey, out var value) && value is HashSet<ulong> joined)
            {
                return joined;
            }

            var guilds = new HashSet<ulong>();
            Context.Items[GuildKey] = guilds;

            return guilds;
        }
    }

    /// <summary>
    /// Handles the disconnection of a client from the SignalR hub, removing the connection from playback subscriptions and performing any necessary cleanup.
    /// </summary>
    /// <param name="exception">The exception that occurred during the disconnection, if any.</param>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        subscriptions.Leave(Context.ConnectionId);
        userRealtimeSubscriptions.Leave(Context.ConnectionId);

        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Allows a client to join a guild, adding the connection to the appropriate group and managing playback subscriptions.
    /// </summary>
    /// <param name="guildId">The ID of the guild to join.</param>
    public async Task JoinGuildAsync(string guildId)
    {
        var userId = GetDiscordUserId();

        if (!ulong.TryParse(guildId, out var parsedGuildId) || parsedGuildId == 0)
        {
            throw new HubException("Invalid guild id.");
        }

        var decision = await identity.CheckGuildAccessAsync(userId, parsedGuildId, Context.ConnectionAborted);
        var hasAccess = decision is GuildAccessStatus.Allowed or GuildAccessStatus.PremiumRequired;

        if (!hasAccess)
        {
            throw new HubException("Guild access denied.");
        }

        if (decision != GuildAccessStatus.Allowed)
        {
            throw new HubException("PremiumRequired: not premium member");
        }

        var stream = await bridge.PollAsync(parsedGuildId, null, Context.ConnectionAborted);

        if (stream.GuildId != parsedGuildId || stream.Head < 0)
        {
            throw new HubException("Invalid playback stream.");
        }

        var topics = RequestedTopics(userScope: false);

        foreach (var topic in topics)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId,
                MobileUpdateGroups.UserGuild(parsedGuildId, userId, topic), Context.ConnectionAborted);
        }
        subscriptions.Join(parsedGuildId, Context.ConnectionId, stream.Head, userId, topics);
        JoinedGuilds.Add(parsedGuildId);
    }

    /// <summary>
    /// Allows a client to leave a guild, removing the connection from the appropriate group and managing playback subscriptions.
    /// </summary>
    /// <param name="guildId">The ID of the guild to leave.</param>
    public async Task LeaveGuildAsync(string guildId)
    {
        var userId = GetDiscordUserId();

        if (!ulong.TryParse(guildId, out var parsedGuildId) || parsedGuildId == 0)
        {
            return;
        }

        var topics = RequestedTopics(userScope: false);

        foreach (var topic in topics)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId,
                MobileUpdateGroups.UserGuild(parsedGuildId, userId, topic), Context.ConnectionAborted);
        }
        subscriptions.Leave(Context.ConnectionId, parsedGuildId);
        JoinedGuilds.Remove(parsedGuildId);
    }

    /// <summary>
    /// Allows a client to join user updates, adding the connection to the appropriate group.
    /// </summary>
    public async Task JoinUserUpdatesAsync()
    {
        var userId = GetDiscordUserId();
        var topics = RequestedTopics(userScope: true);

        foreach (var topic in topics)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId,
                MobileUpdateGroups.User(userId, topic), Context.ConnectionAborted);
        }

        userRealtimeSubscriptions.Join(Context.ConnectionId, userId, topics);
        Context.Items[AccountKey] = true;
    }

    /// <summary>
    /// Allows a client to leave user updates, removing the connection from the appropriate group.
    /// </summary>
    public async Task LeaveUserUpdatesAsync()
    {
        var userId = GetDiscordUserId();

        userRealtimeSubscriptions.Leave(Context.ConnectionId);
        Context.Items.Remove(AccountKey);

        var topics = RequestedTopics(userScope: true);

        foreach (var topic in topics)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, MobileUpdateGroups.User(userId, topic), Context.ConnectionAborted);
        }
    }

    /// <summary>Updates only existing memberships. No identity or guild ID is supplied by the caller.</summary>
    public async Task UpdateSubscriptionsAsync(string topics)
    {
        var userId = GetDiscordUserId();
        var previousGuild = RequestedTopics(userScope: false);
        var previousUser = RequestedTopics(userScope: true);
        var nextGuild = ParseTopics(topics, userScope: false);
        var nextUser = ParseTopics(topics, userScope: true);

        if (!previousGuild.SequenceEqual(nextGuild))
        {
            foreach (var guildId in JoinedGuilds)
            {
                var access = await identity.CheckGuildAccessAsync(userId, guildId, Context.ConnectionAborted);
                if (access != GuildAccessStatus.Allowed)
                {
                    Context.Abort();
                    throw new HubException("Guild access denied.");
                }
            }
        }

        try
        {
            if (!previousGuild.SequenceEqual(nextGuild))
            {
                foreach (var guildId in JoinedGuilds)
                {
                    await ChangeGroupsAsync(previousGuild, nextGuild, topic => MobileUpdateGroups.UserGuild(guildId, userId, topic));
                    subscriptions.UpdateTopics(guildId, Context.ConnectionId, nextGuild);
                }
            }

            if (Context.Items.ContainsKey(AccountKey) && !previousUser.SequenceEqual(nextUser))
            {
                await ChangeGroupsAsync(previousUser, nextUser, topic => MobileUpdateGroups.User(userId, topic));
                userRealtimeSubscriptions.Join(Context.ConnectionId, userId, nextUser);
            }

            Context.Items[TopicKey] = topics;
        }
        catch
        {
            // A partially applied group change must never outlive a failed invocation.
            Context.Abort();
            throw;
        }
    }

    /// <summary>Requests a fresh baseline for one subscribed stream on this socket.</summary>
    public async Task RequestSnapshotAsync(string guildId, string topic)
    {
        var stream = topic switch
        {
            nameof(RealtimeTopic.Queue) => RealtimeTopic.Queue,
            nameof(RealtimeTopic.Playback) => RealtimeTopic.Playback,
            _ => throw new HubException("Unsupported snapshot topic.")
        };
        var userId = GetDiscordUserId();

        if (!ulong.TryParse(guildId, out var id) || !JoinedGuilds.Contains(id)
            || !subscriptions.IsSubscribed(id, Context.ConnectionId, userId, stream)
            || await identity.CheckGuildAccessAsync(userId, id, Context.ConnectionAborted) != GuildAccessStatus.Allowed)
        {
            throw new HubException("Snapshot access denied.");
        }

        subscriptions.RequestSnapshot(id, stream, Context.ConnectionId);
    }

    private async Task ChangeGroupsAsync(RealtimeTopic[] previous, RealtimeTopic[] next, Func<RealtimeTopic, string> group)
    {
        foreach (var removed in previous.Except(next))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, group(removed), Context.ConnectionAborted);
        }

        foreach (var added in next.Except(previous))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, group(added), Context.ConnectionAborted);
        }
    }

    private RealtimeTopic[] RequestedTopics(bool userScope)
    {
        if (Context.Items.TryGetValue(TopicKey, out var updated) && updated is string topics)
        {
            return ParseTopics(topics, userScope);
        }

        var query = Context.GetHttpContext()?.Request.Query;
        var initial = query is not null && query.TryGetValue("topics", out var value) ? value.ToString() : null;

        return ParseTopics(initial, userScope);
    }

    private static RealtimeTopic[] ParseTopics(string? value, bool userScope)
    {
        var available = Enum.GetValues<RealtimeTopic>()
            .Where(topic => (topic is RealtimeTopic.Favorites or RealtimeTopic.Guilds) == userScope);
        var requested = value?.Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        return available.Where(topic => requested is null || requested.Contains(topic.ToString())).ToArray();
    }

    private ulong GetDiscordUserId()
    {
        return TryGetDiscordUserId() ?? throw new HubException("Invalid authenticated user.");
    }

    private ulong? TryGetDiscordUserId()
    {
        var sub = Context.User?.FindFirstValue("sub");
        return ulong.TryParse(sub, out var userId) && userId != 0 ? userId : null;
    }
}
