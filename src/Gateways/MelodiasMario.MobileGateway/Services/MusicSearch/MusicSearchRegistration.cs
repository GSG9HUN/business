using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Threading.RateLimiting;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.MobileGateway.Clients.Constants;

namespace MelodiasMario.MobileGateway.Services.MusicSearch;

/// <summary>Registers Discovery search and its per-user request limit.</summary>
public static class MusicSearchRegistration
{
    private const int RequestsPerWindow = 60;
    private const int WindowSeconds = 60;
    private const string AnonymousPartition = "anonymous";
    private const string SearchPolicy = "music-search";
    private const string OptionsSection = "MusicSearch";
    private const string RateLimitCode = "SearchRateLimited";

    /// <summary>Configures the search transport and rate limiting response.</summary>
    public static IServiceCollection AddMusicSearch(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<MusicSearchOptions>(configuration.GetSection(OptionsSection));
        var settings = InternalClientSettings.Read(configuration, InternalServiceNames.MobileGateway, InternalServiceNames.Discovery);
        services.AddHttpContextAccessor();
        services.AddHttpClient(GatewayClientNames.DiscoverySearch, client => client.Timeout = GatewayClientLimits.DiscoveryTimeout)
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false })
            .RemoveAllLoggers();
        services.AddScoped<IMusicSearchService>(provider => new RemoteMusicSearchProvider(
            provider.GetRequiredService<IHttpContextAccessor>(), provider.GetRequiredService<IHttpClientFactory>(), settings));
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(SearchPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ?? AnonymousPartition,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = RequestsPerWindow,
                    Window = TimeSpan.FromSeconds(WindowSeconds),
                    QueueLimit = 0
                }
            ));

            options.OnRejected = async (context, token) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.HttpContext.Response.Headers.RetryAfter = WindowSeconds.ToString(CultureInfo.InvariantCulture);
                await context.HttpContext.Response.WriteAsJsonAsync(
                    new MusicSearchErrorResponse(RateLimitCode, "Too many search requests. Retry later."),
                    token
                );
            };
        });
        return services;
    }
}
