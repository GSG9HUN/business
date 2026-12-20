using MelodiasMario.Playlists.Api;
using MelodiasMario.Playlists.Api.Security;
using MelodiasMario.Playlists.Api.Features.Realtime;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);
InternalRequestAuthentication.Register(builder.Services, builder.Configuration);
builder.Services.AddPlaylistWriterHost(builder.Configuration);

var app = builder.Build();
InternalRequestAuthentication.Map(app);
app.MapPlaylistWriter();
app.MapPlaylistEvents();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.Run();
