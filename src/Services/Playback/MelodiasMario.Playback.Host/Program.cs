using MelodiasMario.Playback.Host;
using MelodiasMario.Playback.Host.BotCommands;
using MelodiasMario.Playback.Host.Security;
using MelodiasMario.Playback.Infrastructure.Clients;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

if (builder.Configuration.GetValue<bool>("PlaybackOwner:Enabled"))
{
    await MelodiasMario.Playback.Host.Owner.PlaybackOwnerHost.RunAsync(
        builder, connection => new DC_bot.Startup.DiscordRuntime(connection, builder.Configuration), CancellationToken.None);
    return;
}

builder.Services.AddMigrationFoundation();

var internalEnabled = InternalRequestAuthentication.Register(
    builder.Services,
    builder.Configuration);

builder.Services.ConfigurePlaylistTransport(builder.Configuration);

var commandBridge = builder.Configuration.GetValue<bool>("PlaybackCommands:Enabled");
if (commandBridge)
{
    PlaybackCommandEndpoints.Register(builder.Services, builder.Configuration, internalEnabled);
}

var app = builder.Build();

if (internalEnabled)
{
    InternalRequestAuthentication.Map(app);
}

if (commandBridge)
{
    PlaybackCommandEndpoints.Map(app);
}

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.Run();
