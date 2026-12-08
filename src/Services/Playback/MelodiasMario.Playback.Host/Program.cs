using MelodiasMario.Playback.Host;
using MelodiasMario.Playback.Host.Security;
using MelodiasMario.Playback.Infrastructure.Clients;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMigrationFoundation();

var internalEnabled = InternalRequestAuthentication.Register(
    builder.Services,
    builder.Configuration);

builder.Services.ConfigurePlaylistTransport(builder.Configuration);

var app = builder.Build();

if (internalEnabled)
{
    InternalRequestAuthentication.Map(app);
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
