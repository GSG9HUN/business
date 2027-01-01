using System.Net;
using MelodiasMario.MobileGateway.Handlers;

namespace MelodiasMario.MobileGateway.Endpoints;

/// <summary>Checks mobile authentication and translates owner failures for playlist routes.</summary>
internal static class PlaylistFilters
{
    /// <summary>Validates the caller and translates expected failures before returning the response.</summary>
    internal static async ValueTask<object?> DelegateAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        if (!ApiUserContext.TryGetDiscordUserId(http, out _))
        {
            return TypedResults.Unauthorized();
        }

        try
        {
            return await next(context);
        }
        catch (PlaylistPremiumRequiredException)
        {
            return ApiUserContext.ToGuildAccessError(http, GuildAccessStatus.PremiumRequired);
        }
        catch (HttpRequestException exception)
        {
            return TypedResults.StatusCode(exception.StatusCode switch
            {
                HttpStatusCode.Forbidden => StatusCodes.Status403Forbidden,
                HttpStatusCode.NotFound => StatusCodes.Status404NotFound,
                HttpStatusCode.ServiceUnavailable => StatusCodes.Status503ServiceUnavailable,
                _ => StatusCodes.Status502BadGateway
            });
        }
        catch (OperationCanceledException) when (!http.RequestAborted.IsCancellationRequested)
        {
            return TypedResults.StatusCode(StatusCodes.Status504GatewayTimeout);
        }
    }
}
