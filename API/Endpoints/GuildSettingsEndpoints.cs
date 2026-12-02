using API.Handlers.GuildSettings;
using API.Validation;

namespace API.Endpoints;

/// <summary>Registers authenticated guild music settings reads and durable mutations.</summary>
public static class GuildSettingsEndpoints
{
    /// <summary>Maps validated, rate-limited guild settings endpoints.</summary>
    public static RouteGroupBuilder MapGuildSettingsEndpoints(this RouteGroupBuilder group)
    {
        var settings = group.MapGroup("/guilds/{guildId}/music-settings")
            .RequireAuthorization()
            .RequireRateLimiting("music-search")
            .AddEndpointFilter<GuildIdValidationFilter>();
        settings.MapGet("", GuildSettingsHandlers.GetAsync);
        settings.MapPost("", GuildSettingsHandlers.UpdateAsync);
        return group;
    }
}
