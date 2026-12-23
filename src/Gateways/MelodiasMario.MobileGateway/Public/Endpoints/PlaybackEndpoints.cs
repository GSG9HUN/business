using MelodiasMario.MobileGateway.Handlers.Playback;
using MelodiasMario.MobileGateway.Public.Validation;
using MelodiasMario.MobileGateway.Validation;

namespace MelodiasMario.MobileGateway.Public.Endpoints;

/// <summary>
/// Registers the playback HTTP routes and their authorization and validation filters.
/// </summary>
public static class PlaybackEndpoints
{

    /// <summary>
    /// Registers this feature&apos;s routes, handler bindings, authorization, and endpoint filters on the supplied route group.
    /// </summary>
    /// <param name="group">The group value for this operation.</param>
    /// <returns>The supplied route group for additional endpoint registration.</returns>
    public static RouteGroupBuilder MapPlaybackEndpoints(this RouteGroupBuilder group)
    {
        var playback = group.MapGroup("/guilds/{guildId}/playback")
            .RequireAuthorization()
            .AddEndpointFilter<GuildIdValidationFilter>();
        playback.MapPost("/{commandName}", PlaybackHandlers.ExecuteAsync)
            .AddEndpointFilter<CommandNameValidationFilter>();
        playback.MapPost("/seek", PlaybackHandlers.SeekAsync);
        playback.MapGet("/volume", PlaybackHandlers.GetVolumeAsync);
        playback.MapPost("/volume", PlaybackHandlers.SetVolumeAsync);
        playback.MapGet("/audio-effects", AudioEffectsHandlers.GetAsync);
        playback.MapPost("/audio-effects", AudioEffectsHandlers.ApplyAsync);
        playback.MapPost("/audio-effects/presets", AudioEffectsHandlers.SavePresetAsync);
        playback.MapPatch("/repeat-mode", PlaybackHandlers.SetRepeatModeAsync);
        return group;
    }
}
