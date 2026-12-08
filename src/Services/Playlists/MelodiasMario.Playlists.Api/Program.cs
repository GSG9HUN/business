using MelodiasMario.Playlists.Api;
using MelodiasMario.Playlists.Api.Features.PlaylistSnapshot;
using MelodiasMario.Playlists.Api.Security;
using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMigrationFoundation();

var internalEnabled = InternalRequestAuthentication.Register(
    builder.Services,
    builder.Configuration);

// Do not expose a second writer while the legacy adapter owns storage.
var snapshotsEnabled = internalEnabled && builder.Services.Any(item => item.ServiceType == typeof(IPlaylistSnapshotRepository));

if (snapshotsEnabled)
{
    builder.Services.AddScoped<CreatePlaylistFromSnapshotUseCase>();
    builder.Services.AddScoped<GetPlaylistSnapshotUseCase>();
}

var app = builder.Build();

if (internalEnabled)
{
    InternalRequestAuthentication.Map(app);

    if (snapshotsEnabled)
    {
        PlaylistSnapshotEndpoints.Map(app);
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
