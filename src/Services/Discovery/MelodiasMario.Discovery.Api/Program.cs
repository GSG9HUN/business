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
using MelodiasMario.InternalHttp.Hosting;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var staging = builder.Configuration.GetValue<bool>("DiscoveryOwner:StagingWrites");
if (staging && !builder.Environment.IsStaging())
{
    throw new InvalidOperationException("Discovery staging writes require the Staging environment.");
}

var internalEnabled = InternalRequestAuthentication.Register(builder.Services, builder.Configuration);
if (staging)
{
    if (!internalEnabled)
    {
        throw new InvalidOperationException("Discovery operations require internal authentication.");
    }

    RequireCaller("mobile-gateway");
    RequireCaller("playback");
    builder.Services.AddDiscoveryReadiness();
    builder.Services.AddDiscoveryProvider(builder.Configuration);
    builder.Services.AddSearchProvider();
    var database = new NpgsqlConnectionStringBuilder(builder.Configuration.GetConnectionString("Discovery"));
    if (database.Database != "discovery_db" || database.Username != "discovery_runtime")
    {
        throw new InvalidOperationException("Discovery storage requires discovery_runtime on discovery_db.");
    }

    database.SearchPath = "pg_catalog,public";
    builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(database.ConnectionString));
    builder.Services.AddSingleton<ISearchSettingsRepository, SearchSettingsRepository>();
    builder.Services.AddSingleton<ConfigureSearchPickerUseCase>();
    builder.Services.AddSingleton<IFavoriteRepository, FavoriteRepository>();
    builder.Services.AddFavoriteOperations().AddTrackProviders();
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

if (staging)
{
    app.MapDiscoverySearch();
    app.MapSearchPicker();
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
