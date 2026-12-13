using DC_bot.Interface.Service.Persistence.MobileApps;
using DC_bot.Repositories.Guilds;
using DC_bot.Repositories.MobileApps;
using DC_bot.Repositories.MobileAppUserSettings;
using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using MelodiasMario.Identity.Core.Profile;
using MelodiasMario.Identity.Core.Profile.UseCases;
using MelodiasMario.Identity.Core.Users;
using MelodiasMario.Identity.Core.Users.UseCases;

namespace API.Services.Identity;

/// <summary>
/// Composes the migrated Identity reads with temporary legacy persistence adapters.
/// </summary>
internal static class IdentityProfileRegistration
{
    internal static IServiceCollection AddIdentityProfile(this IServiceCollection services)
    {
        services.AddScoped<IUserRepository>(provider => provider.GetRequiredService<MobileAppUserRepository>());
        services.AddScoped<IProfileSettingsRepository>(provider => provider.GetRequiredService<MobileAppUserSettingsRepository>());
        services.AddScoped<IGuildAccessRepository>(provider => new LegacyGuildAccessRepository(
            provider.GetRequiredService<IMobileAppUserRepository>(),
            () => provider.GetRequiredService<IGuildRepository>()));

        services.AddScoped<GetCurrentUserUseCase>();
        services.AddScoped<GetProfileUseCase>();
        services.AddScoped<UpdateProfileSettingsUseCase>();
        services.AddScoped<CheckGuildAccessUseCase>();
        services.AddScoped<GetGuildsUseCase>();
        services.AddScoped<GetGuildUseCase>();

        return services;
    }
}
