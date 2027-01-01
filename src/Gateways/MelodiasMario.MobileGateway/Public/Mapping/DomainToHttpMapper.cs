using MelodiasMario.MobileGateway.Public.Errors;
using MelodiasMario.MobileGateway.Public.Results;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Public.Mapping;

/// <summary>
/// Translates API success and error results into HTTP status codes and response bodies.
/// </summary>
public static class DomainToHttpMapper
{
    /// <summary>Maps a successful API value or delegates its failure to the shared error mapping.</summary>
    public static IResult ToHttpResult<T>(ApiResult<T> result) => result.Success
        ? HttpResults.Ok(result.Value)
        : ToHttpError(result.ErrorCode ?? ApiErrorCode.Unknown, result.ErrorMessage);

    /// <summary>Preserves the gateway response shape for each API failure.</summary>
    public static IResult ToHttpError(ApiErrorCode code, string? message) => code switch
    {
        ApiErrorCode.NotFound => HttpResults.NotFound(new { ErrorMessage = message }),
        ApiErrorCode.Conflict => HttpResults.Conflict(new { ErrorMessage = message }),
        ApiErrorCode.Validation or ApiErrorCode.InvalidInput => HttpResults.BadRequest(new { ErrorMessage = message }),
        ApiErrorCode.Unauthorized => HttpResults.Unauthorized(),
        ApiErrorCode.NotConnected or ApiErrorCode.DbUnavailable =>
            HttpResults.Problem(message, statusCode: StatusCodes.Status503ServiceUnavailable),
        ApiErrorCode.NoActivePlayer => HttpResults.Problem(message, statusCode: StatusCodes.Status409Conflict),
        ApiErrorCode.Forbidden => HttpResults.Problem(message, statusCode: StatusCodes.Status403Forbidden),
        _ => HttpResults.Problem(message ?? "Unknown error")
    };
}
