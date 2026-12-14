using MelodiasMario.Identity.Api;
using MelodiasMario.Identity.Api.Security;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);
InternalRequestAuthentication.Register(builder.Services, builder.Configuration);
if (string.IsNullOrWhiteSpace(builder.Configuration["InternalAuth:Callers:mobile-gateway"]))
{
    throw new InvalidOperationException("Identity requires authenticated mobile-gateway requests.");
}

builder.Services.AddIdentityOwner(builder.Configuration);

var app = builder.Build();
InternalRequestAuthentication.Map(app);
app.MapIdentityEndpoints();
app.MapPlaylistAccess();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.Run();
