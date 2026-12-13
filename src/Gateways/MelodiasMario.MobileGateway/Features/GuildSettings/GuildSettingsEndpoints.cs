namespace MelodiasMario.MobileGateway.Features.GuildSettings;

/// <summary>Registers authenticated guild music settings reads and durable mutations.</summary>
public static class GuildSettingsEndpoints
{
    /// <summary>Maps validated, rate-limited guild settings endpoints.</summary>
    public static RouteGroupBuilder MapGuildSettingsEndpoints<TFilter>(this RouteGroupBuilder group, Delegate get, Delegate update)
        where TFilter : IEndpointFilter
    {
        var settings = group.MapGroup("/guilds/{guildId}/music-settings")
            .RequireAuthorization()
            .RequireRateLimiting("music-search")
            .AddEndpointFilter<TFilter>();
        settings.MapGet("", get);
        settings.MapPost("", update);
        return group;
    }
}
