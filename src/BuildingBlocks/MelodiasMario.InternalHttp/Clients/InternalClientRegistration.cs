using System.Security.Cryptography;
using MelodiasMario.InternalHttp.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MelodiasMario.InternalHttp.Clients;

public static class InternalClientRegistration
{
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(3);

    public static void EnsureDistinctKeys(IConfiguration configuration, params string[] audiences)
    {
        var fingerprints = new HashSet<string>(StringComparer.Ordinal);

        foreach (var audience in audiences)
        {
            var setting = $"InternalClients:{audience}:Key";
            var key = InternalTokenIssuer.ReadKey(configuration[setting], setting);
            var fingerprint = Convert.ToHexString(SHA256.HashData(key));

            if (!fingerprints.Add(fingerprint))
            {
                throw new InvalidOperationException("Each internal target requires a distinct credential.");
            }
        }
    }

    public static void AddProbeClient<TClient>(
        IServiceCollection services,
        IConfiguration configuration,
        string caller,
        string audience,
        Func<HttpClient, InternalClientSettings, TClient> createProbeClient)
        where TClient : InternalProbeClient
    {
        var internalClientSettings = InternalClientSettings.Read(configuration, caller, audience);

        services.AddHttpClient(typeof(TClient).FullName!, client =>
            {
                client.BaseAddress = internalClientSettings.BaseAddress;
                client.Timeout = RequestTimeout;
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                ConnectTimeout = ConnectionTimeout
            })
            .RedactLoggedHeaders(_ => true)
            .AddTypedClient<TClient>((httpClient, _) => createProbeClient(httpClient, internalClientSettings));
    }
}
