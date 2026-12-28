using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Core.Profile;
using MelodiasMario.Identity.Core.Users;
using MelodiasMario.Identity.Persistence.Authentication;
using MelodiasMario.Identity.Persistence.Database;
using MelodiasMario.Identity.Persistence.Guilds;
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
    public static IServiceCollection AddIdentityPersistence(
        this IServiceCollection services,
        string identityConnectionString)
    {
        var connectionStringBuilder = new NpgsqlConnectionStringBuilder(identityConnectionString);

        if (connectionStringBuilder.Database != "identity_db")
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
        services.AddScoped<GuildMembershipStore>();
        services.AddScoped<GuildRealtimeRevisionReader>();

        return services;
    }
}
