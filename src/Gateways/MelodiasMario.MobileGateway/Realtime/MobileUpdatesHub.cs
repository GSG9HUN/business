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
public sealed class MobileUpdatesHub(
    PlaybackSubscriptions subscriptions,
    UserRealtimeSubscriptions userRealtimeSubscriptions,
    IPlaybackCommandBridge bridge,
    IdentityClient identity) : Hub
{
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
        await Groups.AddToGroupAsync(Context.ConnectionId, MobileUpdateGroups.UserGuild(parsedGuildId, userId), Context.ConnectionAborted);
        subscriptions.Join(parsedGuildId, Context.ConnectionId, stream.Head, userId);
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

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, MobileUpdateGroups.UserGuild(parsedGuildId, userId), Context.ConnectionAborted);
        subscriptions.Leave(Context.ConnectionId, parsedGuildId);
    }

    /// <summary>
    /// Allows a client to join user updates, adding the connection to the appropriate group.
    /// </summary>
    public async Task JoinUserUpdatesAsync()
    {
        var userId = GetDiscordUserId();
        await Groups.AddToGroupAsync(Context.ConnectionId, MobileUpdateGroups.User(userId), Context.ConnectionAborted);

        userRealtimeSubscriptions.Join(Context.ConnectionId, userId);
    }

    /// <summary>
    /// Allows a client to leave user updates, removing the connection from the appropriate group.
    /// </summary>
    public async Task LeaveUserUpdatesAsync()
    {
        var userId = GetDiscordUserId();
        userRealtimeSubscriptions.Leave(Context.ConnectionId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, MobileUpdateGroups.User(userId), Context.ConnectionAborted);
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
