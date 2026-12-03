using System.Threading.RateLimiting;
using API.Responses.MusicSearch;
using MelodiasMario.Application.Search.Ports;
using Microsoft.Extensions.Options;

namespace API.Services.MusicSearch;

/// <summary>Composes provider search adapters and the existing authenticated HTTP rate-limit policy.</summary>
public static class MusicSearchRegistration
{
    private const string ConfigurationSection = "MusicSearch";
    private const string HostnameEnvironmentKey = "LAVALINK_HOSTNAME";
    private const string SecuredEnvironmentKey = "LAVALINK_SECURED";
    private const string PortEnvironmentKey = "LAVALINK_PORT";
    private const string PasswordEnvironmentKey = "LAVALINK_PASSWORD";
    private const string EnabledConfigurationValue = "true";
    private const string HttpScheme = "http";
    private const string HttpsScheme = "https";
    private const string BaseAddressSeparator = "/";
    private const char BaseAddressSeparatorCharacter = '/';
    private const string RateLimitPolicy = "music-search";
    private const string SubjectClaim = "sub";
    private const string AnonymousPartition = "anonymous";
    private const string RetryAfterHeaderValue = "60";
    private const string RateLimitedErrorCode = "SearchRateLimited";
    private const int DefaultLavalinkPort = 2333;
    private const int MinimumTimeoutSeconds = 1;
    private const int MaximumTimeoutSeconds = 30;
    private const int MinimumResults = 1;
    private const int MaximumResults = 20;
    private const int MaximumConnectionsPerServer = 8;
    private const int RequestPermitLimit = 60;
    private const int RequestWindowMinutes = 1;
    private const int NoQueuedPermits = 0;

    /// <summary>Preserves search options, typed-client behavior, quota lifetimes and endpoint rate limiting.</summary>
    /// <param name="services">The host service collection.</param>
    /// <param name="configuration">The existing section and environment configuration.</param>
    /// <returns>The supplied service collection.</returns>
    public static IServiceCollection AddMusicSearch(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MusicSearchOptions>()
            .Bind(configuration.GetSection(ConfigurationSection))
            .Configure(options =>
            {
                var host = configuration[HostnameEnvironmentKey];

                if (!string.IsNullOrWhiteSpace(host))
                {
                    var secured = string.Equals(
                        configuration[SecuredEnvironmentKey],
                        EnabledConfigurationValue,
                        StringComparison.OrdinalIgnoreCase
                    );
                    var port = int.TryParse(configuration[PortEnvironmentKey], out var parsed)
                        ? parsed
                        : DefaultLavalinkPort;
                    options.BaseAddress = new UriBuilder(secured ? HttpsScheme : HttpScheme, host, port).Uri.AbsoluteUri;
                }

                options.Password = configuration[PasswordEnvironmentKey] ?? options.Password;
            })
            .Validate(
                options => options.TimeoutSeconds is >= MinimumTimeoutSeconds and <= MaximumTimeoutSeconds
                    && options.MaxResults is >= MinimumResults and <= MaximumResults,
                "Music search timeout must be 1-30 seconds and MaxResults 1-20."
            )
            .Validate(
                options => Uri.TryCreate(options.BaseAddress, UriKind.Absolute, out var uri)
                    && uri.Scheme is HttpScheme or HttpsScheme
                    && string.IsNullOrEmpty(uri.UserInfo),
                "Music search requires an HTTP(S) Lavalink base address."
            )
            .ValidateOnStart();
        services.AddHttpClient<LavalinkSearchClient>((provider, client) =>
            {
                var baseAddress = provider.GetRequiredService<IOptions<MusicSearchOptions>>().Value.BaseAddress;
                client.BaseAddress = new Uri(baseAddress.TrimEnd(BaseAddressSeparatorCharacter) + BaseAddressSeparator);
                client.Timeout = Timeout.InfiniteTimeSpan;
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                MaxConnectionsPerServer = MaximumConnectionsPerServer
            })
            .RemoveAllLoggers();
        services.AddTransient<ISearchProviderGateway, LavalinkSearchGateway>();
        services.AddTransient<IMusicSearchService, MusicSearchService>();
        services.AddSingleton<MusicSearchQuota>();
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(RateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.User.FindFirst(SubjectClaim)?.Value ?? AnonymousPartition,
                userPartition => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = RequestPermitLimit,
                    Window = TimeSpan.FromMinutes(RequestWindowMinutes),
                    QueueLimit = NoQueuedPermits
                }
            ));
            options.OnRejected = async (context, token) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.HttpContext.Response.Headers.RetryAfter = RetryAfterHeaderValue;
                await context.HttpContext.Response.WriteAsJsonAsync(
                    new MusicSearchErrorResponse(RateLimitedErrorCode, "Too many search requests. Retry later."),
                    token
                );
            };
        });
        return services;
    }
}
