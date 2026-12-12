using System.Globalization;
using MelodiasMario.MobileGateway.Features.Search.Responses;

namespace MelodiasMario.MobileGateway.Features.Search;

/// <summary>Bind the public query only after the host has authorized the guild and user.</summary>
public static class MusicSearchHandlers
{
    public static async Task<IResult> SearchAsync(HttpContext context,
        Func<string?, string?, string?, string?, CancellationToken, Task<MusicSearchResponse>> search,
        CancellationToken cancellationToken)
    {
        var query = context.Request.Query;
        foreach (var name in new[] { "provider", "kind", "query", "pageToken" })
        {
            if (query[name].Count > 1)
            {
                return Failure(context, "InvalidRequest", "Query parameters must not be repeated.", 400, null);
            }
        }

        string? Value(string name) => query.TryGetValue(name, out var value) ? value.ToString() : null;
        return Results.Ok(await search(Value("provider"), Value("kind"), Value("query"), Value("pageToken"), cancellationToken));
    }

    public static IResult Failure(HttpContext context, string code, string message, int statusCode, int? retryAfterSeconds)
    {
        if (retryAfterSeconds is int seconds)
        {
            context.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
        }

        return Results.Json(new MusicSearchErrorResponse(code, message), statusCode: statusCode);
    }
}
