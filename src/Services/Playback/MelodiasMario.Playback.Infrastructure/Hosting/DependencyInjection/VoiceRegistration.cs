using Lavalink4NET;
using Lavalink4NET.Extensions;
using Lavalink4NET.Socket;
using MelodiasMario.Playback.Host.Runtime.Configuration;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;

namespace MelodiasMario.Playback.Host.Hosting.DependencyInjection;

public static class VoiceRegistration
{
    private const string HttpClientName = "PlaybackNode";

    private static readonly TimeSpan ResumeTimeout = TimeSpan.FromSeconds(60);

    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(4);

    public static IServiceCollection AddPlaybackVoice(this IServiceCollection services, LavalinkSettings lavalinkSettings)
    {
        var secure = lavalinkSettings.Secured;
        var primary = CreateOrigin(lavalinkSettings.Hostname!, lavalinkSettings);
        var backupHost = Environment.GetEnvironmentVariable("LAVALINK_BACKUP_HOSTNAME");

        var backup = string.IsNullOrWhiteSpace(backupHost)
            ? null
            : CreateOrigin(backupHost, lavalinkSettings);

        services.AddSingleton(new LavalinkRoutes(primary, backup));

        services.AddSingleton<NodeHealth>();
        services.AddSingleton(new LavalinkProcessFence(Environment.GetEnvironmentVariable("MM_LAVALINK_FENCE_ROOT")));
        services.AddSingleton<NodeOwnership>();
        services.AddSingleton<GatewaySessions>();
        services.AddSingleton<DiscordVoiceRecovery>();
        services.AddSingleton<PlaybackInterruptionMonitor>();
        services.AddSingleton<PlayerRecovery>();

        services.AddHttpClient(HttpClientName).ConfigurePrimaryHttpMessageHandler(
                () => new SocketsHttpHandler
                {
                    AllowAutoRedirect = false,
                    ConnectTimeout = ConnectTimeout
                })
            .AddHttpMessageHandler(provider => new NodeRoutingHandler(provider.GetRequiredService<LavalinkRoutes>()));

        services.ConfigureLavalink(options =>
        {
            options.BaseAddress = primary;

            options.WebSocketUri = new UriBuilder(primary)
            {
                Scheme = secure ? "wss" : "ws",
                Path = "/v4/websocket"
            }.Uri;

            options.Passphrase = lavalinkSettings.Password;
            options.HttpClientName = HttpClientName;
            options.ResumptionOptions = new LavalinkSessionResumptionOptions(ResumeTimeout);
        }).AddLavalink();

        DecorateSocketFactory(services);

        return services;
    }

    private static Uri CreateOrigin(string hostname, LavalinkSettings settings)
    {
        var scheme = settings.Secured
            ? "https"
            : "http";

        return new UriBuilder(scheme, hostname, settings.Port).Uri;
    }

    private static void DecorateSocketFactory(IServiceCollection services)
    {
        var original = services.Last(descriptor => descriptor.ServiceType == typeof(ILavalinkSocketFactory));

        services.Remove(original);

        services.AddSingleton<ILavalinkSocketFactory>(provider =>
        {
            var inner = original.ImplementationInstance
                ?? original.ImplementationFactory?.Invoke(provider)
                ?? ActivatorUtilities.CreateInstance(
                    provider,
                    original.ImplementationType!);

            return new RecoverySocketFactory(provider.GetRequiredService<NodeOwnership>(), (ILavalinkSocketFactory)inner, provider.GetRequiredService<LavalinkRoutes>(),
                provider.GetRequiredService<PlaybackInterruptionMonitor>());
        });
    }
}
