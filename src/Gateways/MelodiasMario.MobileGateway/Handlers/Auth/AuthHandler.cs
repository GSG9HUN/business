using API.Errors;
using API.Mapping;
using API.Requests.Auth;
using API.Responses.Auth;
using API.Results;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace API.Handlers.Auth;

public static class AuthHandler
{
    public static async Task<IResult> DiscordStart(
        IdentityClient identity,
        CancellationToken cancellationToken = default)
    {
        var authorizeUrl = await identity.StartDiscordLoginAsync(cancellationToken);
        var result = ApiResult<object>.Ok(new
        {
            AuthorizeUrl = authorizeUrl
        });

        return DomainToHttpMapper.ToHttpResult(result);
    }

    public static async Task<IResult> DiscordCallback(
        string code,
        string state,
        IdentityClient identity,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var ticket = await identity.CompleteDiscordLoginAsync(code, state, cancellationToken);

        if (ticket is null)
        {
            var result = ApiResult<object>.Fail(ApiErrorCode.InvalidInput, "Invalid OAuth state.");

            return DomainToHttpMapper.ToHttpResult(result);
        }

        var redirectUri = configuration["DISCORD_OAUTH_ANDROID_REDIRECT_URI"];

        return HttpResults.Redirect($"{redirectUri}?ticket={Uri.EscapeDataString(ticket)}");
    }

    public static async Task<IResult> Exchange(
        ExchangeRequest request,
        IdentityClient identity,
        CancellationToken cancellationToken)
    {
        var session = await identity.ExchangeAuthTicketAsync(request.Ticket, cancellationToken);

        return ToSessionResult(session);
    }

    public static async Task<IResult> Refresh(
        RefreshRequest request,
        IdentityClient identity,
        CancellationToken cancellationToken)
    {
        var session = await identity.RefreshSessionAsync(request.RefreshToken, cancellationToken);

        return ToSessionResult(session);
    }

    public static async Task<IResult> Logout(
        RefreshRequest request,
        IdentityClient identity,
        CancellationToken cancellationToken)
    {
        await identity.LogoutAsync(request.RefreshToken, cancellationToken);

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
