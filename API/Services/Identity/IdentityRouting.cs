using DC_bot.Repositories.MobileApps;
using MelodiasMario.Identity.Core.Authentication.UseCases;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using MelodiasMario.Identity.Core.Profile.UseCases;
using MelodiasMario.Identity.Core.Users;
using MelodiasMario.Identity.Core.Users.UseCases;
using MelodiasMario.InternalHttp.Clients;

namespace API.Services.Identity;

internal static class IdentityRouting
{
    internal static void AddIdentityRouting(this IServiceCollection services, IConfiguration configuration)
    {
        if (!configuration.GetValue<bool>("IdentityOwner:Enabled"))
        {
            services.AddScoped<IRequesterNameReader>(provider => provider.GetRequiredService<MobileAppUserRepository>());
            services.AddScoped<IStartDiscordLoginUseCase, StartDiscordLoginUseCase>();
            services.AddScoped<ICompleteDiscordLoginUseCase, CompleteDiscordLoginUseCase>();
            services.AddScoped<IExchangeAuthTicketUseCase, ExchangeAuthTicketUseCase>();
            services.AddScoped<IRefreshSessionUseCase, RefreshSessionUseCase>();
            services.AddScoped<ILogoutUseCase, LogoutUseCase>();
            services.AddScoped<IGetCurrentUserUseCase, GetCurrentUserUseCase>();
            services.AddScoped<IGetProfileUseCase, GetProfileUseCase>();
            services.AddScoped<IUpdateProfileSettingsUseCase, UpdateProfileSettingsUseCase>();
            services.AddScoped<IGetGuildsUseCase, GetGuildsUseCase>();
            services.AddScoped<IGetGuildUseCase, GetGuildUseCase>();
            services.AddScoped<ICheckGuildAccessUseCase, CheckGuildAccessUseCase>();
            return;
        }

        if (!configuration.GetValue<bool>("IdentityOwner:ReplaceLegacyMemberships"))
        {
            throw new InvalidOperationException("Owner routing requires explicit legacy membership projection activation.");
        }

        services.AddHttpClient("IdentityProjection", client => client.Timeout = TimeSpan.FromSeconds(15))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false
            })
            .RedactLoggedHeaders(_ => true);
        services.AddSingleton<IdentityProjectionWorker>();
        services.AddHostedService(provider => provider.GetRequiredService<IdentityProjectionWorker>());

        var identitySettings = InternalClientSettings.Read(configuration, "mobile-gateway", "identity");
        services.AddSingleton(identitySettings);
        services.AddHttpClient<IdentityOwnerClient>(client =>
        {
            client.BaseAddress = identitySettings.BaseAddress;
            client.Timeout = TimeSpan.FromSeconds(30);
        })
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false
            })
            .RedactLoggedHeaders(_ => true);

        services.AddScoped<IRequesterNameReader>(provider => provider.GetRequiredService<IdentityOwnerClient>());
        services.AddScoped<IStartDiscordLoginUseCase>(provider => provider.GetRequiredService<IdentityOwnerClient>());
        services.AddScoped<ICompleteDiscordLoginUseCase>(provider => provider.GetRequiredService<IdentityOwnerClient>());
        services.AddScoped<IExchangeAuthTicketUseCase>(provider => provider.GetRequiredService<IdentityOwnerClient>());
        services.AddScoped<IRefreshSessionUseCase>(provider => provider.GetRequiredService<IdentityOwnerClient>());
        services.AddScoped<ILogoutUseCase>(provider => provider.GetRequiredService<IdentityOwnerClient>());
        services.AddScoped<IGetCurrentUserUseCase>(provider => provider.GetRequiredService<IdentityOwnerClient>());
        services.AddScoped<IGetProfileUseCase>(provider => provider.GetRequiredService<IdentityOwnerClient>());
        services.AddScoped<IUpdateProfileSettingsUseCase>(provider => provider.GetRequiredService<IdentityOwnerClient>());
        services.AddScoped<IGetGuildsUseCase>(provider => provider.GetRequiredService<IdentityOwnerClient>());
        services.AddScoped<IGetGuildUseCase>(provider => provider.GetRequiredService<IdentityOwnerClient>());
        services.AddScoped<ICheckGuildAccessUseCase>(provider => provider.GetRequiredService<IdentityOwnerClient>());
    }
}
