using MelodiasMario.InternalHttp.Hosting;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

if (builder.Configuration.GetValue<bool>("PlaybackOwner:Enabled"))
{
    await MelodiasMario.Playback.Host.Owner.PlaybackOwnerHost.RunAsync(
        builder, connection => new DC_bot.Startup.DiscordRuntime(connection, builder.Configuration), CancellationToken.None);
    return;
}

builder.Services.AddUnconfiguredHealthCheck();
var app = builder.Build();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.Run();
