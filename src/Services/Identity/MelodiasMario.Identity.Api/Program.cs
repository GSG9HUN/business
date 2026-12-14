using MelodiasMario.Identity.Api;
using MelodiasMario.Identity.Api.Security;
using MelodiasMario.InternalHttp.Hosting;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

var ownerEnabled = builder.Configuration.GetValue<bool>("IdentityOwner:Enabled");

var internalEnabled = InternalRequestAuthentication.Register(
    builder.Services,
    builder.Configuration);

if (ownerEnabled)
{
    if (!internalEnabled || string.IsNullOrWhiteSpace(builder.Configuration["InternalAuth:Callers:mobile-gateway"]))
    {
        throw new InvalidOperationException("Identity requires authenticated mobile-gateway requests.");
    }

    builder.Services.AddIdentityOwner(builder.Configuration);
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

if (ownerEnabled)
{
    app.MapIdentityEndpoints();
    app.MapPlaylistAccess();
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
