using MelodiasMario.Discovery.Api;
using MelodiasMario.Discovery.Api.Search;
using MelodiasMario.Discovery.Api.Security;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Core.Search.UseCases;
using MelodiasMario.Discovery.Infrastructure.Search;
using MelodiasMario.Discovery.Persistence.Search;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMigrationFoundation();

var internalEnabled = InternalRequestAuthentication.Register(
    builder.Services,
    builder.Configuration);

var enableSearch = builder.Configuration.GetValue<bool>("DiscoverySearch:Enabled");
var enablePicker = builder.Configuration.GetValue<bool>("DiscoveryPicker:Enabled");

if ((enableSearch || enablePicker) && !internalEnabled)
{
    throw new InvalidOperationException("Discovery operations require internal authentication.");
}

if (enableSearch)
{
    RequireCaller("mobile-gateway");
    builder.Services.AddSearchOptions(builder.Configuration).AddSearchProvider();
}

if (enablePicker)
{
    RequireCaller("playback");
    var database = new NpgsqlConnectionStringBuilder(builder.Configuration.GetConnectionString("Discovery"));

    if (database.Database != "discovery_db" || database.Username != "discovery_runtime")
    {
        throw new InvalidOperationException("Picker storage requires discovery_runtime on discovery_db.");
    }

    builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(database.ConnectionString));
    builder.Services.AddSingleton<ISearchSettingsRepository, SearchSettingsRepository>();
    builder.Services.AddSingleton<ConfigureSearchPickerUseCase>();
}

var app = builder.Build();

if (internalEnabled)
{
    InternalRequestAuthentication.Map(app);
}

if (enableSearch)
{
    app.MapDiscoverySearch();
}

if (enablePicker)
{
    app.MapSearchPicker();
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

void RequireCaller(string caller)
{
    if (string.IsNullOrWhiteSpace(builder.Configuration[$"InternalAuth:Callers:{caller}"]))
    {
        throw new InvalidOperationException($"Missing Discovery credential for {caller}.");
    }
}
