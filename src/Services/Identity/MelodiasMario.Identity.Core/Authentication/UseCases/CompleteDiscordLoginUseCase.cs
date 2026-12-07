namespace MelodiasMario.Identity.Core.Authentication.UseCases;

/// <summary>
/// Validates state, synchronizes the authenticated identity and issues a one-time login ticket.
/// </summary>
public sealed class CompleteDiscordLoginUseCase : ICompleteDiscordLoginUseCase
{
    private readonly IOAuthStateStore _oauthStateStore;
    private readonly IDiscordOAuthProvider _discordOAuthProvider;
    private readonly ILoginUserRepository _loginUserRepository;
    private readonly IAuthTicketStore _authTicketStore;

    public CompleteDiscordLoginUseCase(
        IOAuthStateStore oauthStateStore,
        IDiscordOAuthProvider discordOAuthProvider,
        ILoginUserRepository loginUserRepository,
        IAuthTicketStore authTicketStore)
    {
        _oauthStateStore = oauthStateStore;
        _discordOAuthProvider = discordOAuthProvider;
        _loginUserRepository = loginUserRepository;
        _authTicketStore = authTicketStore;
    }

    public async Task<string?> ExecuteAsync(
        string code,
        string state,
        CancellationToken cancellationToken)
    {
        if (!_oauthStateStore.Consume(state))
        {
            return null;
        }

        var identity = await _discordOAuthProvider.GetIdentityAsync(code, cancellationToken);

        await _loginUserRepository.SynchronizeAsync(identity, cancellationToken);

        return _authTicketStore.Create(identity.User.DiscordUserId);
    }
}
