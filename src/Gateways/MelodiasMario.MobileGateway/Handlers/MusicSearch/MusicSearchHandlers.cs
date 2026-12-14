using MelodiasMario.MobileGateway.Services.MusicSearch;
using GatewaySearch = MelodiasMario.MobileGateway.Features.Search.MusicSearchHandlers;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Handlers.MusicSearch;

public static class MusicSearchHandlers
{
    public static Task<IResult> GetCapabilitiesAsync(HttpContext context, IdentityClient users,
        IMusicSearchService service, CancellationToken cancellationToken) =>
        AuthorizedAsync(context, users, async () => HttpResults.Ok(await service.GetCapabilitiesAsync(cancellationToken)), cancellationToken);

    public static Task<IResult> SearchAsync(HttpContext context, IdentityClient users,
        IMusicSearchService service, CancellationToken cancellationToken) =>
        AuthorizedAsync(context, users, () => GatewaySearch.SearchAsync(context, service.SearchAsync, cancellationToken), cancellationToken);

    private static async Task<IResult> AuthorizedAsync(HttpContext context, IdentityClient users,
        Func<Task<IResult>> operation, CancellationToken cancellationToken)
    {
        var guildId = (ulong)context.Items["guildId"]!;
        var (_, error) = await ApiUserContext.RequireGuildAccessAsync(context, users, guildId, cancellationToken);
        if (error is not null)
        {
            return error;
        }

        context.Response.Headers.CacheControl = "no-store";
        try
        {
            return await operation();
        }
        catch (MusicSearchException exception)
        {
            return GatewaySearch.Failure(context, exception.Code, exception.Message, exception.StatusCode, exception.RetryAfterSeconds);
        }
    }
}
