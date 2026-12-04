using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using MelodiasMario.Playback.Host;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddMigrationFoundation();

var app = builder.Build();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });
app.Run();
