using System.Text;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using MelodiasMario.Identity.Core.Language;
using MelodiasMario.Identity.Core.Language.UseCases;
using MelodiasMario.Identity.Core.Profile.UseCases;
using MelodiasMario.Identity.Core.Users.UseCases;
using MelodiasMario.Identity.Infrastructure.Authentication;
using MelodiasMario.Identity.Persistence;
using MelodiasMario.Identity.Persistence.Language;

namespace MelodiasMario.Identity.Api;

/// <summary>Configures the private Identity host against an already migrated owner database.</summary>
public static class IdentityOwnerRegistration
{
    public static void AddIdentityOwner(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Identity")
            ?? throw new InvalidOperationException("Missing Identity connection string.");

        services.AddIdentityPersistence(connectionString);
        services.AddOptions<AppAuthOptions>()
            .Bind(configuration.GetSection("AppAuth"))
            .Validate(options => !string.IsNullOrWhiteSpace(options.SigningKey)
                && Encoding.UTF8.GetByteCount(options.SigningKey) >= 32
                && !string.IsNullOrWhiteSpace(options.Issuer)
                && !string.IsNullOrWhiteSpace(options.Audience), "Invalid mobile token configuration.")
            .ValidateOnStart();
        services.AddOptions<DiscordOAuthOptions>()
            .Bind(configuration.GetSection("DiscordOAuth"))
            .Validate(options => !string.IsNullOrWhiteSpace(options.ClientId)
                && !string.IsNullOrWhiteSpace(options.ClientSecret)
                && Uri.TryCreate(options.RedirectUri, UriKind.Absolute, out _), "Invalid Discord OAuth configuration.")
            .ValidateOnStart();

        services.AddScoped<GuildLanguageStore>();
        services.AddScoped<IGuildLanguageRepository>(provider => provider.GetRequiredService<GuildLanguageStore>());
        services.AddScoped<SetGuildLanguageUseCase>();
        services.AddScoped<PlaybackEntitlementReader>();
        services.AddIdentityAuthentication();
        services.AddScoped<GetCurrentUserUseCase>();
        services.AddScoped<GetProfileUseCase>();
        services.AddScoped<UpdateProfileSettingsUseCase>();
        services.AddScoped<GetGuildsUseCase>();
        services.AddScoped<GetGuildUseCase>();
        services.AddScoped<CheckGuildAccessUseCase>();
        services.AddHealthChecks().AddCheck<IdentityDatabaseHealthCheck>("identity-storage", tags: new[] { "ready" });
    }
}
