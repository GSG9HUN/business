using MelodiasMario.InternalHttp.Hosting;
using MelodiasMario.Playlists.Api;
using MelodiasMario.Playlists.Api.Security;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);
var internalEnabled = InternalRequestAuthentication.Register(builder.Services, builder.Configuration);
var staging = builder.Configuration.GetValue<bool>("PlaylistOwner:StagingWrites");

if (staging)
{
    if (!builder.Environment.IsStaging() || !internalEnabled)
    {
        throw new InvalidOperationException("Staging writes require the Staging environment and internal authentication.");
    }

    builder.Services.AddPlaylistWriterHost(builder.Configuration);
}
else
{
    builder.Services.AddUnconfiguredHealthCheck();
}

var app = builder.Build();

if (internalEnabled)
{
    InternalRequestAuthentication.Map(app);
}

if (staging)
{
    app.MapPlaylistWriter();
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
