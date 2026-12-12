using MelodiasMario.Discovery.Api;
using MelodiasMario.Discovery.Api.Features;
using MelodiasMario.Discovery.Api.Search;
using MelodiasMario.Discovery.Api.Security;
using MelodiasMario.Discovery.Core.Favorites;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Core.Search.UseCases;
using MelodiasMario.Discovery.Infrastructure.Search;
using MelodiasMario.Discovery.Infrastructure.Tracks;
using MelodiasMario.Discovery.Persistence.Favorites;
using MelodiasMario.Discovery.Persistence.Search;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var staging = builder.Configuration.GetValue<bool>("DiscoveryOwner:StagingWrites");
if (staging && !builder.Environment.IsStaging())
{
    throw new InvalidOperationException("Discovery staging writes require the Staging environment.");
}

builder.Services.AddDiscoveryReadiness(staging);

var internalEnabled = InternalRequestAuthentication.Register(
    builder.Services,
    builder.Configuration);

var enableSearch = staging || builder.Configuration.GetValue<bool>("DiscoverySearch:Enabled");
var enablePicker = staging || builder.Configuration.GetValue<bool>("DiscoveryPicker:Enabled");
var enableContent = staging || builder.Configuration.GetValue<bool>("DiscoveryContent:Enabled");

if ((enableSearch || enablePicker || enableContent) && !internalEnabled)
{
    throw new InvalidOperationException("Discovery operations require internal authentication.");
}

if (enableSearch || enableContent)
{
    RequireCaller("mobile-gateway");
    builder.Services.AddDiscoveryProvider(builder.Configuration, staging);
    if (enableSearch)
    {
        builder.Services.AddSearchProvider();
    }
    else
    {
        builder.Services.AddLavalinkReader();
    }
}

if (enablePicker || enableContent)
{
    RequireCaller("playback");
    var database = new NpgsqlConnectionStringBuilder(builder.Configuration.GetConnectionString("Discovery"));
    if (database.Database != "discovery_db" || database.Username != "discovery_runtime")
    {
        throw new InvalidOperationException("Discovery storage requires discovery_runtime on discovery_db.");
    }

    database.SearchPath = "pg_catalog,public";
    builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(database.ConnectionString));
}

if (enablePicker)
{
    builder.Services.AddSingleton<ISearchSettingsRepository, SearchSettingsRepository>();
    builder.Services.AddSingleton<ConfigureSearchPickerUseCase>();
}

if (enableContent)
{
    builder.Services.AddSingleton<IFavoriteRepository, FavoriteRepository>();
    builder.Services.AddFavoriteOperations().AddTrackProviders();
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

if (enableContent)
{
    app.MapDiscoveryContent();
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
