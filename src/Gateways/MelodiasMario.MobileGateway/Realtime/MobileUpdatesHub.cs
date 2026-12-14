using System.Security.Claims;
using MelodiasMario.MobileGateway.Public.Realtime;
using MelodiasMario.MobileGateway.Public.Realtime.Listening;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace MelodiasMario.MobileGateway.Realtime;

[Authorize]
public sealed class MobileUpdatesHub(
    PlaybackSubscriptions subscriptions,
    IPlaybackCommandBridge bridge,
    IdentityClient identity) : Hub
{
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        subscriptions.Leave(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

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

    public async Task JoinUserUpdatesAsync()
    {
        var userId = GetDiscordUserId();
        await Groups.AddToGroupAsync(Context.ConnectionId, MobileUpdateGroups.User(userId), Context.ConnectionAborted);
    }

    public async Task LeaveUserUpdatesAsync()
    {
        var userId = GetDiscordUserId();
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
