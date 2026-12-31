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
using MelodiasMario.InternalHttp.Clients;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
InternalRequestAuthentication.Register(builder.Services, builder.Configuration);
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
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IFavoriteRepository>(provider =>
{
    var accessor = provider.GetRequiredService<IHttpContextAccessor>();

    return new FavoriteRepository(
        provider.GetRequiredService<NpgsqlDataSource>(),
        () => OperationHeader.Read(accessor.HttpContext)
    );
});
builder.Services.AddSingleton<FavoriteRevisionReader>();
builder.Services.AddFavoriteOperations().AddTrackProviders();

var app = builder.Build();
InternalRequestAuthentication.Map(app);
app.MapDiscoverySearch();
app.MapSearchPicker();
app.MapDiscoveryContent();
app.MapFavoriteRealtime();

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
