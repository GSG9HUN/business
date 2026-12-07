namespace MelodiasMario.Identity.Core.Authentication.UseCases;

/// <summary>
/// Creates the OAuth state and returns the Discord authorization URL.
/// </summary>
public sealed class StartDiscordLoginUseCase : IStartDiscordLoginUseCase
{
    private readonly IOAuthStateStore _oauthStateStore;
    private readonly IDiscordOAuthProvider _discordOAuthProvider;

    public StartDiscordLoginUseCase(IOAuthStateStore oauthStateStore, IDiscordOAuthProvider discordOAuthProvider)
    {
        _oauthStateStore = oauthStateStore;
        _discordOAuthProvider = discordOAuthProvider;
    }

    public Task<string> ExecuteAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(Execute());
    }

    public string Execute()
    {
        var state = _oauthStateStore.Create();

        return _discordOAuthProvider.CreateAuthorizeUrl(state);
    }
}
