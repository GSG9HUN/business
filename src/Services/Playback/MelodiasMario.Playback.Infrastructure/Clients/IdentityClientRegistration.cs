using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.Playback.Core.MusicSettings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MelodiasMario.Playback.Infrastructure.Clients;

/// <summary>Shares the authenticated Identity transport between Discord language and premium operations.</summary>
public static class IdentityClientRegistration
{
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

    public const string ClientName = "IdentityLanguage";

    public static IServiceCollection AddPlaybackIdentityClient(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(InternalClientSettings.Read(configuration, InternalServiceNames.Playback, InternalServiceNames.Identity));
        services.AddHttpClient(ClientName, client => client.Timeout = RequestTimeout)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false
            })
            .RedactLoggedHeaders(_ => true);
        return services.AddSingleton<IdentityLanguageTransport>()
            .AddSingleton<IGuildPremiumAccess, IdentityPremiumClient>();
    }
}
