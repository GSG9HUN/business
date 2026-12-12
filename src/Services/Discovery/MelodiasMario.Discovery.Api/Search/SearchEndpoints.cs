using System.Globalization;
using MelodiasMario.Discovery.Contracts.Search;
using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Core.Search.UseCases;
using MelodiasMario.InternalHttp.Security;
using Npgsql;

namespace MelodiasMario.Discovery.Api.Search;

/// <summary>Only the gateway delegates an authorized guild search. Only Playback delegates personal preferences.</summary>
public static class SearchEndpoints
{
    public static void MapDiscoverySearch(this WebApplication app)
    {
        var search = app.MapGroup("/internal/v1/guilds/{guildId}/music-search")
            .RequireAuthorization(InternalAuthentication.Policy)
            .AddEndpointFilter(AuthorizeSearchAsync);

        search.MapGet("/capabilities", async (GetMusicSearchCapabilitiesUseCase getMusicSearchCapabilitiesUseCase, CancellationToken ct) =>
            Results.Ok(await getMusicSearchCapabilitiesUseCase.ExecuteAsync(ct)));
        search.MapPost("", async (SearchRequest request, SearchMusicUseCase searchMusicUseCase, CancellationToken ct) =>
            Results.Ok(await searchMusicUseCase.ExecuteAsync(request.Provider, request.Kind, request.Query, request.PageToken, ct)));
    }

    public static void MapSearchPicker(this WebApplication app)
    {
        var picker = app.MapGroup("/internal/v1/me/search-picker").RequireAuthorization(InternalAuthentication.Policy);
        picker.MapGet("", (HttpContext http, ConfigureSearchPickerUseCase configureSearchPickerUseCase, CancellationToken ct) =>
            ConfigureAsync(http, null, configureSearchPickerUseCase, ct));
        picker.MapPut("", (HttpContext http, SearchPickerSetting setting, ConfigureSearchPickerUseCase configureSearchPickerUseCase,
            CancellationToken ct) => ConfigureAsync(http, setting.Enabled, configureSearchPickerUseCase, ct));
    }

    private static async ValueTask<object?> AuthorizeSearchAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        http.Response.Headers.CacheControl = "no-store";

        if (!http.User.HasClaim("iss", "mobile-gateway") || http.User.HasClaim(claim => claim.Type == "sub")
            || !ulong.TryParse(http.Request.RouteValues["guildId"]?.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out var guildId)
            || !InternalAuthentication.HasDelegatedGuild(http.User, guildId))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            return await next(context);
        }
        catch (MusicSearchException exception)
        {
            if (exception.RetryAfterSeconds is int retry)
            {
                http.Response.Headers.RetryAfter = retry.ToString(CultureInfo.InvariantCulture);
            }

            return Results.Json(new MusicSearchErrorResponse(exception.Code, exception.Message), statusCode: exception.StatusCode);
        }
    }

    private static async Task<IResult> ConfigureAsync(HttpContext http, bool? enabled,
        ConfigureSearchPickerUseCase configureSearchPickerUseCase, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "no-store";
        var subjects = http.User.FindAll("sub").ToArray();

        if (!http.User.HasClaim("iss", "playback") || subjects.Length != 1
            || http.User.HasClaim(claim => claim.Type is "guild_id" or "actor_id")
            || !ulong.TryParse(subjects[0].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var userId) || userId == 0)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            var value = await configureSearchPickerUseCase.ExecuteAsync(userId, enabled, ct);
            return Results.Ok(new SearchPickerSetting(value));
        }
        catch (Exception exception) when (!ct.IsCancellationRequested && exception is NpgsqlException or TimeoutException)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }
}
