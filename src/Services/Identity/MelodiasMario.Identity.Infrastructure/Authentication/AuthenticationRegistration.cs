using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Core.Authentication.UseCases;
using MelodiasMario.Identity.Infrastructure.Authentication.Discord;
using Microsoft.Extensions.DependencyInjection;

namespace MelodiasMario.Identity.Infrastructure.Authentication;

/// <summary>
/// Registers Identity authentication components without configuring storage or activating routes.
/// </summary>
public static class AuthenticationRegistration
{
    public static IServiceCollection AddIdentityAuthentication(this IServiceCollection services)
    {
        services.AddMemoryCache();
        services.AddHttpClient<IDiscordOAuthProvider, DiscordOAuthService>();
        services.AddSingleton<ITokenService, AppTokenService>();
        services.AddSingleton<IOAuthStateStore, OAuthStateStore>();
        services.AddSingleton<IAuthTicketStore, AuthTicketStore>();

        services.AddScoped<StartDiscordLoginUseCase>();
        services.AddScoped<CompleteDiscordLoginUseCase>();
        services.AddScoped<ExchangeAuthTicketUseCase>();
        services.AddScoped<RefreshSessionUseCase>();
        services.AddScoped<LogoutUseCase>();

        return services;
    }
}
