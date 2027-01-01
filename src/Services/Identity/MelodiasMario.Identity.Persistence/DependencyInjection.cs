using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Core.Language;
using MelodiasMario.Identity.Core.Profile;
using MelodiasMario.Identity.Core.Users;
using MelodiasMario.Identity.Persistence.Authentication;
using MelodiasMario.Identity.Persistence.Database;
using MelodiasMario.Identity.Persistence.Guilds;
using MelodiasMario.Identity.Persistence.Language;
using MelodiasMario.Identity.Persistence.Profile;
using MelodiasMario.Identity.Persistence.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace MelodiasMario.Identity.Persistence;

/// <summary>
/// Registers owner persistence explicitly. No migration or database connection occurs at registration.
/// </summary>
public static class DependencyInjection
{
    private const string DatabaseName = "identity_db";

    /// <summary>Registers scoped repositories and a stateless readiness probe over the singleton context factory.</summary>
    public static IServiceCollection AddIdentityPersistence(
        this IServiceCollection services,
        string identityConnectionString)
    {
        var connectionStringBuilder = new NpgsqlConnectionStringBuilder(identityConnectionString);

        if (connectionStringBuilder.Database != DatabaseName)
        {
            throw new InvalidOperationException("Identity persistence requires the identity_db database.");
        }

        services.AddDbContextFactory<IdentityDbContext>(dbContextOptions =>
            dbContextOptions.UseNpgsql(identityConnectionString));

        services.AddScoped<GuildRepository>();
        services.AddScoped<IGuildRepository>(provider => provider.GetRequiredService<GuildRepository>());
        services.AddScoped<IGuildAccessRepository>(provider => provider.GetRequiredService<GuildRepository>());
        services.AddScoped<UserRepository>();
        services.AddScoped<IRequesterNameReader>(provider => provider.GetRequiredService<UserRepository>());
        services.AddScoped<IUserRepository>(provider => provider.GetRequiredService<UserRepository>());
        services.AddScoped<ILoginUserRepository>(provider => provider.GetRequiredService<UserRepository>());
        services.AddScoped<IProfileSettingsRepository, ProfileSettingsRepository>();
        services.AddScoped<IAuthSessionRepository, AuthSessionRepository>();
        services.AddScoped<IPlaylistAccessReader>(provider => provider.GetRequiredService<GuildRepository>());
        services.AddScoped<GuildMembershipStore>();
        services.AddScoped<IGuildMembershipStore>(provider => provider.GetRequiredService<GuildMembershipStore>());
        services.AddScoped<GuildRealtimeRevisionReader>();
        services.AddScoped<IGuildRealtimeRevisionReader>(provider => provider.GetRequiredService<GuildRealtimeRevisionReader>());
        services.AddScoped<IGuildLanguageRepository, GuildLanguageStore>();
        services.AddScoped<IPlaybackEntitlementReader, PlaybackEntitlementReader>();
        services.AddSingleton<IdentityStorageProbe>();

        return services;
    }
}
