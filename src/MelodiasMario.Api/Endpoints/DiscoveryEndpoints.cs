using API.Handlers.Discovery;
using API.Validation;

namespace API.Endpoints;

/// <summary>Registers discovery routes and shared authorization filters.</summary>
public static class DiscoveryEndpoints
{
    /// <summary>Maps discovery reads and owner-scoped favorite mutations.</summary>
    public static RouteGroupBuilder MapDiscoveryEndpoints(this RouteGroupBuilder group)
    {
        var discovery = group.MapGroup("/guilds/{guildId}/discovery")
            .RequireAuthorization()
            .RequireRateLimiting("music-search")
            .AddEndpointFilter<GuildIdValidationFilter>();
        discovery.MapGet("/{kind}", DiscoveryHandlers.ReadAsync);
        discovery.MapPost("/favorites/current", DiscoveryHandlers.SaveAsync);
        discovery.MapDelete("/favorites/{favoriteId:long}", DiscoveryHandlers.RemoveAsync);
        return group;
    }

}
