using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using MelodiasMario.InternalHttp.Security;
using Microsoft.Extensions.DependencyInjection;

namespace MelodiasMario.InternalHttp.Clients;

public static class InternalClientRegistration
{
    public static void EnsureDistinctKeys(IConfiguration configuration, params string[] audiences)
    {
        var fingerprints = new HashSet<string>(StringComparer.Ordinal);
        foreach (var audience in audiences)
        {
            var setting = $"InternalClients:{audience}:Key";
            var key = InternalTokenIssuer.ReadKey(configuration[setting], setting);
            if (!fingerprints.Add(Convert.ToHexString(SHA256.HashData(key))))
                throw new InvalidOperationException("Each internal target requires a distinct credential.");
        }
    }

    public static void AddProbeClient<TClient>(IServiceCollection services, IConfiguration configuration,
        string caller, string audience, Func<HttpClient, InternalClientSettings, TClient> factory)
        where TClient : InternalProbeClient
    {
        var settings = InternalClientSettings.Read(configuration, caller, audience);
        services.AddHttpClient(typeof(TClient).FullName!, client =>
            {
                client.BaseAddress = settings.BaseAddress;
                client.Timeout = TimeSpan.FromSeconds(5);
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                ConnectTimeout = TimeSpan.FromSeconds(3)
            })
            .RedactLoggedHeaders(_ => true)
            .AddTypedClient<TClient>((http, _) => factory(http, settings));
    }
}
