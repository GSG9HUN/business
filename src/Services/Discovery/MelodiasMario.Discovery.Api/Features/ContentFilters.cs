using System.Data.Common;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using MelodiasMario.Discovery.Contracts;
using MelodiasMario.Discovery.Core.Favorites.UseCases;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.Discovery.Api.Features;

/// <summary>Validates the caller and request scope for content operations.</summary>
internal static class ContentFilters
{
    private const string UnavailableCode = "DiscoveryUnavailable";

    /// <summary>Validates the caller and translates expected failures before returning the response.</summary>
    internal static async ValueTask<object?> AuthorizeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        http.Response.Headers.CacheControl = InternalHttpDefaults.NoStore;
        var playback = http.User.HasClaim(JwtRegisteredClaimNames.Iss, InternalServiceNames.Playback);
        var subjects = http.User.FindAll(JwtRegisteredClaimNames.Sub).ToArray();

        if ((!playback && !http.User.HasClaim(JwtRegisteredClaimNames.Iss, InternalServiceNames.MobileGateway))
            || http.User.HasClaim(c => c.Type is InternalTokenIssuer.GuildClaim or InternalTokenIssuer.ActorClaim))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        if (subjects.Length == AppConstants.SingleValueCount
            && ulong.TryParse(subjects[0].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var userId)
            && userId != AppConstants.InvalidId)
        {
            http.Items[typeof(FavoriteUseCase)] = userId;
        }
        else if (!playback
            || subjects.Length != AppConstants.NoValues
            || http.GetEndpoint()?.Metadata.GetMetadata<AllowAutomaticRadio>() is null)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            return await next(context);
        }
        catch (ArgumentException)
        {
            return Results.BadRequest();
        }
        catch (MusicSearchException exception)
        {
            return Results.Json(new DiscoveryError(exception.Code), statusCode: exception.StatusCode);
        }
        catch (Exception exception) when (!http.RequestAborted.IsCancellationRequested && exception is DbException or TimeoutException)
        {
            return Results.Json(new DiscoveryError(UnavailableCode), statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    /// <summary>Allows Playback to request radio without a user subject.</summary>
    internal sealed class AllowAutomaticRadio;
}
