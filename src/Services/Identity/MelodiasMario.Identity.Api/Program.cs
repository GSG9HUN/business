using MelodiasMario.Identity.Api;
using MelodiasMario.Identity.Api.Security;
using MelodiasMario.Identity.Core.Guilds.UseCases;
using MelodiasMario.Identity.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMigrationFoundation();

var internalEnabled = InternalRequestAuthentication.Register(
    builder.Services,
    builder.Configuration);

var ownerReadsEnabled = builder.Configuration.GetValue<bool>("Identity:OwnerReadsEnabled");
if (ownerReadsEnabled)
{
    if (!internalEnabled)
    {
        throw new InvalidOperationException("Identity owner reads require internal authentication.");
    }

    var identityConnectionString = builder.Configuration.GetConnectionString("Identity")
        ?? throw new InvalidOperationException("Identity connection string is required.");
    builder.Services.AddIdentityPersistence(identityConnectionString);
    builder.Services.AddScoped<CheckGuildAccessUseCase>();
}

var app = builder.Build();

if (internalEnabled)
{
    InternalRequestAuthentication.Map(app);
}

if (ownerReadsEnabled)
{
    GuildAccessEndpoints.Map(app);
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
