using System.Security.Cryptography;
using MelodiasMario.Playback.Host.BotCommands;
using MelodiasMario.Playback.Host.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace MelodiasMario.InternalHttp.IntegrationTests;

internal static class PlaybackCommandFixture
{
    internal static async Task<WebApplication> StartAsync(
        Action<WebApplicationBuilder> configure, Action<WebApplication>? mapViews = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        var config = builder.Configuration;
        config["InternalAuth:Enabled"] = "true";
        config["InternalAuth:Callers:mobile-gateway"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        config["ConnectionStrings:Playback"] = "Host=unused.invalid;Database=playback_db;Username=playback_runtime";
        PlaybackCommandEndpoints.Register(builder.Services, config,
            InternalRequestAuthentication.Register(builder.Services, config));
        configure(builder);

        var app = builder.Build();
        mapViews?.Invoke(app);
        PlaybackCommandEndpoints.Map(app);
        await app.StartAsync();
        return app;
    }
}
