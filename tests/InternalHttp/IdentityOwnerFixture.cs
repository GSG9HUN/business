using System.Security.Cryptography;
using MelodiasMario.Identity.Api;
using MelodiasMario.Identity.Api.Security;
using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Core.Users;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MelodiasMario.InternalHttp.IntegrationTests;

internal static class IdentityOwnerFixture
{
    internal static readonly byte[] GatewayKey = RandomNumberGenerator.GetBytes(32);
    internal static readonly byte[] PlaybackKey = RandomNumberGenerator.GetBytes(32);

    internal static async Task<WebApplication> StartAsync(
        IGuildAccessRepository? guildAccessRepository = null, IGuildRepository? guildRepository = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["InternalAuth:Enabled"] = "true",
            ["InternalAuth:Callers:mobile-gateway"] = Convert.ToBase64String(GatewayKey),
            ["InternalAuth:Callers:playback"] = Convert.ToBase64String(PlaybackKey),
            ["ConnectionStrings:Identity"] = "Host=localhost;Database=identity_db;Username=identity_runtime",
            ["AppAuth:SigningKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            ["AppAuth:Issuer"] = "test",
            ["AppAuth:Audience"] = "mobile",
            ["DiscordOAuth:ClientId"] = "fixture",
            ["DiscordOAuth:ClientSecret"] = "fixture",
            ["DiscordOAuth:RedirectUri"] = "https://example.invalid/callback"
        });

        InternalRequestAuthentication.Register(builder.Services, builder.Configuration);
        builder.Services.AddIdentityOwner(builder.Configuration);
        builder.Services.AddSingleton(guildAccessRepository ?? new FixtureGuildAccessRepository());
        if (guildRepository is not null)
        {
            builder.Services.AddSingleton(guildRepository);
        }
        builder.Services.AddSingleton<IRequesterNameReader, FixtureRequesterNames>();
        var app = builder.Build();
        InternalRequestAuthentication.Map(app);
        app.MapIdentityEndpoints();
        await app.StartAsync();

        return app;
    }
}
