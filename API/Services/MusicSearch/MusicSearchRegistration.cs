using System.Threading.RateLimiting;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Infrastructure.Search;
using MelodiasMario.InternalHttp.Clients;

namespace API.Services.MusicSearch;

/// <summary>
/// Registers typed search configuration, the HTTP client, provider quota, and endpoint rate limiting.
/// </summary>
public static class MusicSearchRegistration
{

    /// <summary>
    /// Registers search options, factory-managed HTTP access, provider quotas, and the authenticated rate-limit policy.
    /// </summary>
    /// <param name="services">The injected services dependency.</param>
    /// <param name="configuration">The configuration value for this operation.</param>
    /// <returns>The computed add music search result.</returns>
    public static IServiceCollection AddMusicSearch(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSearchOptions(configuration);

        var remoteOwner = configuration.GetValue<bool>("DiscoveryOwner:RemoteEnabled");
        if (remoteOwner || configuration.GetValue<bool>("DiscoverySearch:RemoteEnabled"))
        {
            if (!remoteOwner && !configuration.GetValue<bool>("DiscoveryContent:RemoteEnabled"))
            {
                services.AddLavalinkReader();
            }

            var settings = InternalClientSettings.Read(configuration, "mobile-gateway", "discovery");
            services.AddHttpContextAccessor();
            services.AddHttpClient("discovery-search", client => client.Timeout = TimeSpan.FromSeconds(65))
                .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false })
                .RemoveAllLoggers();
            services.AddScoped<IMusicSearchService>(provider => new RemoteMusicSearchProvider(
                provider.GetRequiredService<IHttpContextAccessor>(), provider.GetRequiredService<IHttpClientFactory>(), settings));
        }
        else
        {
            services.AddSearchProvider();
            services.AddTransient<IMusicSearchService, LocalMusicSearchService>();
        }

        services.AddRateLimiter(options =>
        {
            options.AddPolicy("music-search", context => RateLimitPartition.GetFixedWindowLimiter(context.User.FindFirst("sub")?.Value ?? "anonymous", _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
            options.OnRejected = async (context, token) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.HttpContext.Response.Headers.RetryAfter = "60";
                await context.HttpContext.Response.WriteAsJsonAsync(new MusicSearchErrorResponse("SearchRateLimited", "Too many search requests. Retry later."), token);
            };
        });
        return services;
    }
}
