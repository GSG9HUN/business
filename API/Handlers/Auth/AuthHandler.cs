using API.Errors;
using API.Mapping;
using API.Requests.Auth;
using API.Responses.Auth;
using API.Results;
using MelodiasMario.Identity.Core.Authentication.Models;
using MelodiasMario.Identity.Core.Authentication.UseCases;
using MelodiasMario.Identity.Infrastructure.Authentication;
using Microsoft.Extensions.Options;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace API.Handlers.Auth;

/// <summary>
/// Adapts the existing mobile HTTP contract to Identity authentication use cases.
/// </summary>
public static class AuthHandler
{
    public static async Task<IResult> DiscordStart(
        IStartDiscordLoginUseCase startDiscordLoginUseCase,
        CancellationToken cancellationToken = default)
    {
        var authorizeUrl = await startDiscordLoginUseCase.ExecuteAsync(cancellationToken);
        var result = ApiResult<object>.Ok(new { AuthorizeUrl = authorizeUrl });

        return DomainToHttpMapper.ToHttpResult(result);
    }

    public static async Task<IResult> DiscordCallback(
        string code,
        string state,
        ICompleteDiscordLoginUseCase completeDiscordLoginUseCase,
        IOptions<DiscordOAuthOptions> discordOAuthOptions,
        CancellationToken cancellationToken)
    {
        var ticket = await completeDiscordLoginUseCase.ExecuteAsync(code, state, cancellationToken);

        if (ticket is null)
        {
            var result = ApiResult<object>.Fail(ApiErrorCode.InvalidInput, "Invalid OAuth state.");

            return DomainToHttpMapper.ToHttpResult(result);
        }

        var redirectUri = discordOAuthOptions.Value.AndroidRedirectUri;

        return HttpResults.Redirect($"{redirectUri}?ticket={Uri.EscapeDataString(ticket)}");
    }

    public static async Task<IResult> Exchange(
        ExchangeRequest request,
        IExchangeAuthTicketUseCase exchangeAuthTicketUseCase,
        CancellationToken cancellationToken)
    {
        var session = await exchangeAuthTicketUseCase.ExecuteAsync(request.Ticket, cancellationToken);

        return ToSessionResult(session);
    }

    public static async Task<IResult> Refresh(
        RefreshRequest request,
        IRefreshSessionUseCase refreshSessionUseCase,
        CancellationToken cancellationToken)
    {
        var session = await refreshSessionUseCase.ExecuteAsync(request.RefreshToken, cancellationToken);

        return ToSessionResult(session);
    }

    public static async Task<IResult> Logout(
        RefreshRequest request,
        ILogoutUseCase logoutUseCase,
        CancellationToken cancellationToken)
    {
        await logoutUseCase.ExecuteAsync(request.RefreshToken, cancellationToken);

        return HttpResults.NoContent();
    }

    private static IResult ToSessionResult(AuthSession? session)
    {
        if (session is null)
        {
            var error = ApiResult<object>.Fail(ApiErrorCode.Unauthorized, "Unauthorized.");

            return DomainToHttpMapper.ToHttpResult(error);
        }

        var response = new AuthSessionResponse(
            session.AccessToken,
            session.RefreshToken,
            session.ExpiresInSeconds,
            session.ExpiresAtMillis);

        return DomainToHttpMapper.ToHttpResult(ApiResult<object>.Ok(response));
    }
}
