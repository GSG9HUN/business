using System.Text;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using MelodiasMario.Identity.Core.Language.UseCases;
using MelodiasMario.Identity.Core.Profile.UseCases;
using MelodiasMario.Identity.Core.Users.UseCases;
using MelodiasMario.Identity.Infrastructure.Authentication;
using MelodiasMario.Identity.Persistence;
using MelodiasMario.InternalHttp.Constants;

namespace MelodiasMario.Identity.Api;

/// <summary>Configures the private Identity host against an already migrated owner database.</summary>
public static class IdentityOwnerRegistration
{
    private const int MinimumSigningKeyBytes = 32;
    private const string ConnectionName = "Identity";
    private const string AppAuthSection = "AppAuth";
    private const string DiscordOAuthSection = "DiscordOAuth";
    private const string ReadinessCheck = "identity-storage";

    /// <summary>Connects the private HTTP routes to Identity workflows, adapters and storage.</summary>
    public static void AddIdentityOwner(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionName)
            ?? throw new InvalidOperationException("Missing Identity connection string.");

        services.AddIdentityPersistence(connectionString);
        services.AddOptions<AppAuthOptions>()
            .Bind(configuration.GetSection(AppAuthSection))
            .Validate(options => !string.IsNullOrWhiteSpace(options.SigningKey)
                && Encoding.UTF8.GetByteCount(options.SigningKey) >= MinimumSigningKeyBytes
                && !string.IsNullOrWhiteSpace(options.Issuer)
                && !string.IsNullOrWhiteSpace(options.Audience), "Invalid mobile token configuration.")
            .ValidateOnStart();
        services.AddOptions<DiscordOAuthOptions>()
            .Bind(configuration.GetSection(DiscordOAuthSection))
            .Validate(options => !string.IsNullOrWhiteSpace(options.ClientId)
                && !string.IsNullOrWhiteSpace(options.ClientSecret)
                && Uri.TryCreate(options.RedirectUri, UriKind.Absolute, out _), "Invalid Discord OAuth configuration.")
            .ValidateOnStart();

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<GuildMembershipService>();
        services.AddScoped<PlaybackGuildService>();
        services.AddScoped<GetPlaylistAccessUseCase>();
        services.AddScoped<UserBatchQueries>();
        services.AddScoped<SetGuildLanguageUseCase>();
        services.AddIdentityAuthentication();
        services.AddScoped<GetCurrentUserUseCase>();
        services.AddScoped<GetProfileUseCase>();
        services.AddScoped<UpdateProfileSettingsUseCase>();
        services.AddScoped<GetGuildsUseCase>();
        services.AddScoped<GetGuildUseCase>();
        services.AddScoped<CheckGuildAccessUseCase>();
        services.AddHealthChecks()
            .AddCheck<IdentityDatabaseHealthCheck>(ReadinessCheck, tags: new[] { InternalHttpDefaults.ReadinessTag });
    }
}
