using Lavalink4NET.Extensions;
using MelodiasMario.Playback.Host.Runtime.Configuration;

namespace MelodiasMario.Playback.Host.Hosting.DependencyInjection;

public static class VoiceRegistration
{
    public static IServiceCollection AddPlaybackVoice(this IServiceCollection services, LavalinkSettings lavalinkSettings)
    {
        return services.ConfigureLavalink(options =>
        {
            var httpScheme = lavalinkSettings.Secured ? "https" : "http";
            var wsScheme = lavalinkSettings.Secured ? "wss" : "ws";
            options.BaseAddress = new Uri($"{httpScheme}://{lavalinkSettings.Hostname}:{lavalinkSettings.Port}");
            options.WebSocketUri = new Uri($"{wsScheme}://{lavalinkSettings.Hostname}:{lavalinkSettings.Port}/v4/websocket");
            options.Passphrase = lavalinkSettings.Password;
        })
            .AddLavalink();
    }
}
