namespace MelodiasMario.MobileGateway.Features.Search;

/// <summary>Preserve authenticated GET routes while Discovery receives internal signed requests.</summary>
public static class MusicSearchEndpoints
{
    public static RouteGroupBuilder MapMusicSearchRoutes<TGuildFilter>(this RouteGroupBuilder group,
        Delegate capabilities, Delegate search) where TGuildFilter : IEndpointFilter
    {
        var routes = group.MapGroup("/guilds/{guildId}/music-search")
            .RequireAuthorization()
            .RequireRateLimiting("music-search")
            .AddEndpointFilter<TGuildFilter>();
        routes.MapGet("/capabilities", capabilities);
        routes.MapGet("", search);
        return group;
    }
}
