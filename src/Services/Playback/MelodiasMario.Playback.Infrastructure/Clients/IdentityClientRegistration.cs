using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.Playback.Core.MusicSettings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MelodiasMario.Playback.Infrastructure.Clients;

/// <summary>Shares the authenticated Identity transport between Discord language and premium operations.</summary>
public static class IdentityClientRegistration
{
    public const string ClientName = "IdentityLanguage";

    public static IServiceCollection AddPlaybackIdentityClient(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(InternalClientSettings.Read(configuration, "playback", "identity"));
        services.AddHttpClient(ClientName, client => client.Timeout = TimeSpan.FromSeconds(10))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false
            })
            .RedactLoggedHeaders(_ => true);
        return services.AddSingleton<IGuildPremiumAccess, IdentityPremiumClient>();
    }
}
