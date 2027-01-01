using MelodiasMario.Discovery.Api.Features;
using MelodiasMario.Discovery.Api.Search;
using MelodiasMario.Discovery.Api.Security;
using MelodiasMario.Discovery.Api;
using MelodiasMario.Discovery.Core.Favorites.UseCases;
using MelodiasMario.Discovery.Core.Search.UseCases;
using MelodiasMario.Discovery.Infrastructure.Search;
using MelodiasMario.Discovery.Infrastructure.Tracks;
using MelodiasMario.Discovery.Persistence;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Constants;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

const string ConnectionName = "Discovery";

var builder = WebApplication.CreateBuilder(args);
InternalRequestAuthentication.Register(builder.Services, builder.Configuration);
RequireCaller(InternalServiceNames.MobileGateway);
RequireCaller(InternalServiceNames.Playback);
builder.Services.AddDiscoveryReadiness();
builder.Services.AddDiscoveryProvider(builder.Configuration);
builder.Services.AddSearchProvider();
builder.Services.AddHttpContextAccessor();
builder.Services.AddDiscoveryStorage(
    builder.Configuration.GetConnectionString(ConnectionName),
    provider => OperationHeader.Read(provider.GetRequiredService<IHttpContextAccessor>().HttpContext)
);
builder.Services.AddSingleton<ConfigureSearchPickerUseCase>();
builder.Services.AddSingleton<GetFavoriteRevisionsUseCase>();
builder.Services.AddFavoriteOperations()
    .AddTrackProviders();

var app = builder.Build();
InternalRequestAuthentication.Map(app);
app.MapDiscoverySearch();
app.MapSearchPicker();
app.MapDiscoveryContent();
app.MapFavoriteRealtime();

app.MapHealthChecks(InternalHttpDefaults.LivenessPath, new HealthCheckOptions
{
    Predicate = _ => false
});

app.MapHealthChecks(InternalHttpDefaults.ReadinessPath, new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains(InternalHttpDefaults.ReadinessTag)
});

app.Run();

void RequireCaller(string caller)
{
    if (string.IsNullOrWhiteSpace(builder.Configuration[InternalHttpDefaults.CallerKeyPrefix + caller]))
    {
        throw new InvalidOperationException($"Missing Discovery credential for {caller}.");
    }
}
