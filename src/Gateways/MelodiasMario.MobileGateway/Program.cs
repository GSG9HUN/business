using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using MelodiasMario.MobileGateway;
using MelodiasMario.MobileGateway.Clients;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddMigrationFoundation();
InternalClientsRegistration.Register(builder.Services, builder.Configuration);

var app = builder.Build();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });
app.Run();
