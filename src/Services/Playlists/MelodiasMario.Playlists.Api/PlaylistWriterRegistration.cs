using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playlists.Api.Features.Catalog;
using MelodiasMario.Playlists.Api.Features.PlaylistSnapshot;
using MelodiasMario.Playlists.Api.Security;
using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using MelodiasMario.Playlists.Persistence;

namespace MelodiasMario.Playlists.Api;

internal static class PlaylistWriterRegistration
{
    internal static void AddPlaylistWriterHost(this IServiceCollection services, IConfiguration configuration)
    {
        var seconds = configuration.GetValue<int>("PlaylistOwner:AdmissionSeconds");

        if (seconds is < 1 or > 5)
        {
            throw new InvalidOperationException("Set an explicit admission lifetime of 1 to 5 seconds.");
        }

        var settings = InternalClientSettings.Read(configuration, "playlists", "identity");
        foreach (var caller in new[] { "playback", "playback-mobile", "mobile-gateway" })
        {
            if (string.IsNullOrWhiteSpace(configuration[$"InternalAuth:Callers:{caller}"]))
            {
                throw new InvalidOperationException($"Missing caller credential for {caller}.");
            }
        }

        foreach (var limit in new[] { "MaxPlaylistsPerGuild", "MaxTracksPerPlaylist", "MaxImportedTracks" })
        {
            if (configuration.GetValue<int>($"PlaylistOptions:{limit}") < 1)
            {
                throw new InvalidOperationException($"Supply a positive limit for {limit}.");
            }
        }

        services.AddSingleton(settings);
        services.AddHealthChecks().AddCheck<PlaylistReadiness>("playlist-owner", tags: ["ready"],
            timeout: TimeSpan.FromSeconds(5));

        services.AddHttpContextAccessor();
        services.AddHttpClient("playlist-identity", client => client.Timeout = TimeSpan.FromSeconds(3))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false })
            .RedactLoggedHeaders(_ => true);
        services.AddScoped(provider => new IdentityPlaylistAdmission(
            provider.GetRequiredService<IHttpContextAccessor>(), provider.GetRequiredService<IHttpClientFactory>(),
            settings, TimeSpan.FromSeconds(seconds)));
        services.AddScoped<IPlaylistAdmission>(provider => provider.GetRequiredService<IdentityPlaylistAdmission>());
        services.AddSingleton(new PlaylistTrackLimits(
            configuration.GetValue<int>("PlaylistOptions:MaxPlaylistsPerGuild", 5),
            configuration.GetValue<int>("PlaylistOptions:MaxTracksPerPlaylist", 100),
            configuration.GetValue<int>("PlaylistOptions:MaxImportedTracks", 100)));
        services.AddScoped(provider => new PlaylistWriteOrigin(
            OperationHeader.Read(provider.GetRequiredService<IHttpContextAccessor>().HttpContext)
        ));
        services.AddPlaylistWriter(configuration.GetConnectionString("Playlists"));
        services.AddScoped<CreatePlaylistUseCase>();
        services.AddScoped<GetPlaylistsUseCase>();
        services.AddScoped<RenamePlaylistUseCase>();
        services.AddScoped<DeletePlaylistUseCase>();
        services.AddScoped<SetPlaylistArtworkUseCase>();
        services.AddScoped<RemovePlaylistTrackUseCase>();
        services.AddScoped<CreatePlaylistFromSnapshotUseCase>();
        services.AddScoped<GetPlaylistSnapshotUseCase>();
    }

    internal static void MapPlaylistWriter(this WebApplication app)
    {
        app.MapGet("/internal/v1/playlists/{id:long}/metadata", PlaylistCatalogEndpoints.ResolveMobileAsync)
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(HandleFailureAsync);

        // Recovery can only settle an immutable command. It must still work after membership expires.
        app.MapPost("/internal/v1/guilds/{guildId}/playlists/settle", PlaylistCatalogEndpoints.SettleAsync)
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(HandleFailureAsync);

        var guild = app.MapGroup("/internal/v1/guilds/{guildId}")
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(HandleFailureAsync)
            .AddEndpointFilter(AdmitAsync);

        guild.MapCatalog();
        PlaylistSnapshotEndpoints.MapOperations(guild.MapGroup("/playlist-snapshots"));
    }

    private static async ValueTask<object?> AdmitAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;

        if (!ulong.TryParse(http.Request.RouteValues["guildId"]?.ToString(), out var guildId))
        {
            return Results.BadRequest();
        }

        var admission = http.RequestServices.GetRequiredService<IPlaylistAdmission>();
        await admission.GetAsync(guildId, http.RequestAborted);
        return await next(context);
    }

    private static async ValueTask<object?> HandleFailureAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        http.Response.Headers.CacheControl = "no-store";

        try
        {
            return await next(context);
        }
        catch (PlaylistAdmissionException exception)
        {
            return Results.StatusCode(exception.StatusCode);
        }
        catch (Exception exception) when (!http.RequestAborted.IsCancellationRequested
            && exception is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }
}
