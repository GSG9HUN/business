using API.Errors;
using API.Mapping;
using API.Requests.Auth;
using API.Responses.Auth;
using API.Results;
using API.Services.Auth;
using HttpResults = Microsoft.AspNetCore.Http.Results;
using MelodiasMario.Application.Authentication;
using MelodiasMario.Application.Authentication.Models;
using Microsoft.Extensions.Options;

namespace API.Handlers.Auth;

/// <summary>Maps mobile authentication workflows to the established HTTP contract.</summary>
public static class AuthHandler
{
    /// <summary>Returns the Discord authorization URL with newly cached callback state.</summary>
    public static Task<IResult> DiscordStart(AuthenticationService authenticationService)
    {
        var authorizeUrl = authenticationService.StartDiscordLogin();
        var result = ApiResult<object>.Ok(new { AuthorizeUrl = authorizeUrl });
        return Task.FromResult(DomainToHttpMapper.ToHttpResult(result));
    }

    /// <summary>Maps a synchronized Discord login to the configured mobile redirect.</summary>
    public static async Task<IResult> DiscordCallback(
        string code,
        string state,
        AuthenticationService authenticationService,
        IOptions<DiscordOAuthOptions> options,
        CancellationToken ct
    )
    {
        var ticket = await authenticationService.CompleteDiscordLoginAsync(code, state, ct);

        if (ticket is null)
        {
            var failed = ApiResult<object>.Fail(ApiErrorCode.InvalidInput, "Invalid OAuth state.");
            return DomainToHttpMapper.ToHttpResult(failed);
        }

        return HttpResults.Redirect($"{options.Value.AndroidRedirectUri}?ticket={Uri.EscapeDataString(ticket)}");
    }

    /// <summary>Exchanges a mobile ticket for the established session response.</summary>
    public static async Task<IResult> Exchange(
        ExchangeRequest request,
        AuthenticationService authenticationService,
        CancellationToken ct
    )
    {
        return MapSession(await authenticationService.ExchangeAsync(request.Ticket, ct));
    }

    /// <summary>Rotates a refresh session and maps authorization failures.</summary>
    public static async Task<IResult> Refresh(
        RefreshRequest request,
        AuthenticationService authenticationService,
        CancellationToken ct
    )
    {
        return MapSession(await authenticationService.RefreshAsync(request.RefreshToken, ct));
    }

    /// <summary>Revokes a stored refresh session and returns no content.</summary>
    public static async Task<IResult> Logout(
        RefreshRequest request,
        AuthenticationService authenticationService,
        CancellationToken ct
    )
    {
        await authenticationService.LogoutAsync(request.RefreshToken, ct);
        return HttpResults.NoContent();
    }

    /// <summary>Preserves the HTTP session payload and unauthorized error envelope.</summary>
    private static IResult MapSession(AuthenticationSession? session)
    {
        if (session is null)
        {
            return DomainToHttpMapper.ToHttpResult(ApiResult<object>.Fail(ApiErrorCode.Unauthorized, "Unauthorized."));
        }

        var response = new AuthSessionResponse(
            session.AccessToken,
            session.RefreshToken,
            session.ExpiresInSeconds,
            session.ExpiresAtMillis
        );
        return DomainToHttpMapper.ToHttpResult(ApiResult<object>.Ok(response));
    }
}
