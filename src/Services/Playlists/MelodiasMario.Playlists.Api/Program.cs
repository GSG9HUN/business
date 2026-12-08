using MelodiasMario.Playlists.Api;
using MelodiasMario.Playlists.Api.Features.PlaylistSnapshot;
using MelodiasMario.Playlists.Api.Security;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using MelodiasMario.Playlists.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMigrationFoundation();

var internalEnabled = InternalRequestAuthentication.Register(
    builder.Services,
    builder.Configuration);

var verifyCopy = builder.Configuration.GetValue<bool>("PlaylistOwner:VerifyCopy");

if (verifyCopy)
{
    if (!internalEnabled)
    {
        throw new InvalidOperationException("Playlist verification requires internal authentication.");
    }

    builder.Services.AddPlaylistVerification(builder.Configuration.GetConnectionString("Playlists"));
    builder.Services.AddScoped<GetPlaylistSnapshotUseCase>();
}

var app = builder.Build();

if (internalEnabled)
{
    InternalRequestAuthentication.Map(app);

    if (verifyCopy)
    {
        PlaylistSnapshotEndpoints.Map(app, allowWrites: false);
    }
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
