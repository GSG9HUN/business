namespace MelodiasMario.Identity.Core.Authentication.UseCases;

/// <summary>
/// Validates state, synchronizes the authenticated identity and issues a one-time login ticket.
/// </summary>
public sealed class CompleteDiscordLoginUseCase
{
    private readonly IOAuthStateStore _stateStore;
    private readonly IDiscordOAuthProvider _oauthProvider;
    private readonly ILoginUserRepository _userRepository;
    private readonly IAuthTicketStore _ticketStore;

    public CompleteDiscordLoginUseCase(
        IOAuthStateStore stateStore,
        IDiscordOAuthProvider oauthProvider,
        ILoginUserRepository userRepository,
        IAuthTicketStore ticketStore)
    {
        _stateStore = stateStore;
        _oauthProvider = oauthProvider;
        _userRepository = userRepository;
        _ticketStore = ticketStore;
    }

    public async Task<string?> ExecuteAsync(
        string code,
        string state,
        CancellationToken cancellationToken)
    {
        if (!_stateStore.Consume(state))
        {
            return null;
        }

        var identity = await _oauthProvider.GetIdentityAsync(code, cancellationToken);

        await _userRepository.SynchronizeAsync(identity, cancellationToken);

        return _ticketStore.Create(identity.User.DiscordUserId);
    }
}
