namespace MelodiasMario.Identity.Core.Authentication.UseCases;

/// <summary>
/// Creates the OAuth state and returns the Discord authorization URL.
/// </summary>
public sealed class StartDiscordLoginUseCase
{
    private readonly IOAuthStateStore _stateStore;
    private readonly IDiscordOAuthProvider _oauthProvider;

    public StartDiscordLoginUseCase(IOAuthStateStore stateStore, IDiscordOAuthProvider oauthProvider)
    {
        _stateStore = stateStore;
        _oauthProvider = oauthProvider;
    }

    public string Execute()
    {
        var state = _stateStore.Create();

        return _oauthProvider.CreateAuthorizeUrl(state);
    }
}
