using MelodiasMario.Playlists.Api;
using MelodiasMario.Playlists.Api.Features.PlaylistSnapshot;
using MelodiasMario.Playlists.Api.Security;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using MelodiasMario.Playlists.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

var internalEnabled = InternalRequestAuthentication.Register(
    builder.Services,
    builder.Configuration);

var verifyCopy = builder.Configuration.GetValue<bool>("PlaylistOwner:VerifyCopy");

var rehearseWrites = builder.Configuration.GetValue<bool>("PlaylistOwner:RehearseWrites");

var staging = builder.Configuration.GetValue<bool>("PlaylistOwner:StagingWrites");

if (staging && (!builder.Environment.IsStaging() || rehearseWrites))
{
    throw new InvalidOperationException("Staging writes require the Staging environment and exclusive storage mode.");
}

if (!staging)
{
    builder.Services.AddMigrationFoundation();
}

if (rehearseWrites || staging)
{
    if (verifyCopy || !internalEnabled)
    {
        throw new InvalidOperationException("Writer rehearsal requires internal authentication and exclusive storage mode.");
    }

    builder.Services.AddPlaylistWriterHost(builder.Configuration, staging);
}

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

    if (rehearseWrites || staging)
    {
        app.MapPlaylistWriter();
    }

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
