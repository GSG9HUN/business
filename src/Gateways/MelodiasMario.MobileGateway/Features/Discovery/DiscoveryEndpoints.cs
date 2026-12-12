namespace MelodiasMario.MobileGateway.Features.Discovery;

/// <summary>Hosts bind their authorized snapshot and favorite handlers to the same public routes.</summary>
public static class DiscoveryEndpoints
{
    public static RouteGroupBuilder MapDiscoveryRoutes<TGuildFilter>(this RouteGroupBuilder group,
        Delegate read, Delegate save, Delegate remove) where TGuildFilter : IEndpointFilter
    {
        var discovery = group.MapGroup("/guilds/{guildId}/discovery")
            .RequireAuthorization()
            .RequireRateLimiting("music-search")
            .AddEndpointFilter<TGuildFilter>();
        discovery.MapGet("/{kind}", read);
        discovery.MapPost("/favorites/current", save);
        discovery.MapDelete("/favorites/{favoriteId:long}", remove);
        return group;
    }
}
