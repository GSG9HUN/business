using MelodiasMario.InternalHttp.Hosting;
using MelodiasMario.MobileGateway;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

var enabled = builder.Configuration.GetValue<bool>("Gateway:Enabled");
if (enabled)
{
    MobileApi.Register(builder.Services, builder.Configuration);
}
else
{
    builder.Services.AddUnconfiguredHealthCheck();
}

var app = builder.Build();
if (enabled)
{
    MobileApi.Map(app);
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
