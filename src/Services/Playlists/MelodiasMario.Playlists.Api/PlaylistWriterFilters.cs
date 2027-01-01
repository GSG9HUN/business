using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.Playlists.Contracts.Catalog.Constants;
using MelodiasMario.Playlists.Core.Playlists;

namespace MelodiasMario.Playlists.Api;

/// <summary>Checks playlist admission and maps access failures to the owner HTTP contract.</summary>
internal static class PlaylistWriterFilters
{
    /// <summary>Checks guild access and reports premium denials to the gateway.</summary>
    internal static async ValueTask<object?> AdmitAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;

        if (!ulong.TryParse(http.Request.RouteValues[InternalHttpDefaults.GuildRouteKey]?.ToString(), out var guildId))
        {
            return Results.BadRequest();
        }

        var admission = http.RequestServices.GetRequiredService<IPlaylistAdmission>();
        await admission.GetAsync(guildId, http.RequestAborted);
        return await next(context);
    }

    /// <summary>Preserves the denial reason for authenticated mobile callers.</summary>
    internal static async ValueTask<object?> HandleFailureAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        http.Response.Headers.CacheControl = InternalHttpDefaults.NoStore;

        try
        {
            return await next(context);
        }
        catch (InvalidPlaylistCommandException)
        {
            return Results.BadRequest();
        }
        catch (PlaylistAccessException exception)
        {
            if (exception.Failure == PlaylistAccessFailure.PremiumRequired)
            {
                http.Response.Headers[PlaylistAdmissionHeaders.Denial] = PlaylistAdmissionHeaders.PremiumRequired;
            }

            return exception.Failure switch
            {
                PlaylistAccessFailure.GuildNotFound => Results.NotFound(),
                PlaylistAccessFailure.Expired => Results.StatusCode(StatusCodes.Status503ServiceUnavailable),
                _ => Results.StatusCode(StatusCodes.Status403Forbidden)
            };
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
