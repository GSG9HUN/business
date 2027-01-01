using MelodiasMario.MobileGateway.Constants;
using MelodiasMario.MobileGateway.Public.Errors;
using static Microsoft.AspNetCore.Http.Results;
using HttpConstants = MelodiasMario.InternalHttp.Constants.AppConstants;

namespace MelodiasMario.MobileGateway.Public.Validation;

/// <summary>
/// Validates a nonzero Discord guild route identifier and stores its parsed value for handlers.
/// </summary>
public sealed class GuildIdValidationFilter : IEndpointFilter
{

    /// <summary>
    /// Rejects invalid guild route values or stores the parsed identifier before calling the next filter.
    /// </summary>
    /// <param name="context">The context value for this operation.</param>
    /// <param name="next">The next value for this operation.</param>
    /// <returns>The computed invoke result.</returns>
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var routeValues = context.HttpContext.Request.RouteValues;
        var guildIdString = routeValues[GatewayRequestKeys.GuildId]?.ToString();

        if (string.IsNullOrEmpty(guildIdString)
            || !ulong.TryParse(guildIdString, out var guildId)
            || guildId == HttpConstants.InvalidId)
        {
            return BadRequest(new
            {
                Code = ApiErrorCode.Validation,
                Message = "Invalid request.",
                Errors = new Dictionary<string, string> { [GatewayRequestKeys.GuildId] = "Invalid guild id." }
            });
        }

        context.HttpContext.Items[GatewayRequestKeys.GuildId] = guildId;
        return await next(context);
    }
}
