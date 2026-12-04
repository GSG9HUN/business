using MelodiasMario.Playlists.Api;
using MelodiasMario.Playlists.Api.Security;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMigrationFoundation();

var internalEnabled = InternalRequestAuthentication.Register(
    builder.Services,
    builder.Configuration);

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
