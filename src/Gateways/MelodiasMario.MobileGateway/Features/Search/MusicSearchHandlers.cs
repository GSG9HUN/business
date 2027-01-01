using System.Globalization;
using HttpConstants = MelodiasMario.InternalHttp.Constants.AppConstants;

namespace MelodiasMario.MobileGateway.Features.Search;

/// <summary>Bind the public query only after the host has authorized the guild and user.</summary>
public static class MusicSearchHandlers
{
    private const string ProviderParameter = "provider";
    private const string KindParameter = "kind";
    private const string QueryParameter = "query";
    private const string PageTokenParameter = "pageToken";
    private const string InvalidRequestCode = "InvalidRequest";

    /// <summary>Rejects repeated query parameters before forwarding the authorized search.</summary>
    public static async Task<IResult> SearchAsync(HttpContext context,
        Func<string?, string?, string?, string?, CancellationToken, Task<MusicSearchResponse>> search,
        CancellationToken cancellationToken)
    {
        var query = context.Request.Query;

        foreach (var name in new[] { ProviderParameter, KindParameter, QueryParameter, PageTokenParameter })
        {
            if (query[name].Count > HttpConstants.SingleValueCount)
            {
                return Failure(context, InvalidRequestCode, "Query parameters must not be repeated.", StatusCodes.Status400BadRequest, null);
            }
        }

        string? Value(string name) => query.TryGetValue(name, out var value) ? value.ToString() : null;
        var result = await search(
            Value(ProviderParameter),
            Value(KindParameter),
            Value(QueryParameter),
            Value(PageTokenParameter),
            cancellationToken
        );

        return Results.Ok(result);
    }

    /// <summary>Returns the provider error and any retry delay in seconds.</summary>
    public static IResult Failure(HttpContext context, string code, string message, int statusCode, int? retryAfterSeconds)
    {
        if (retryAfterSeconds is { } seconds)
        {
            context.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
        }

        return Results.Json(new MusicSearchErrorResponse(code, message), statusCode: statusCode);
    }
}
