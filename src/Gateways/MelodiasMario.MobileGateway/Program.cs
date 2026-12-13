using MelodiasMario.MobileGateway;
using MelodiasMario.MobileGateway.Clients;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

var enabled = builder.Configuration.GetValue<bool>("Gateway:Enabled");
if (enabled)
{
    MobileApi.Register(builder.Services, builder.Configuration);
}
else
{
    builder.Services.AddMigrationFoundation();
    InternalClientsRegistration.Register(builder.Services, builder.Configuration);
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
