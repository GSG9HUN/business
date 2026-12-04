namespace MelodiasMario.Identity.Infrastructure.Authentication;

/// <summary>
/// Configuration for Discord OAuth and mobile callback addresses.
/// </summary>
public sealed class DiscordOAuthOptions
{
    public string ClientId
    {
        get;
        set;
    } = string.Empty;

    public string ClientSecret
    {
        get;
        set;
    } = string.Empty;

    public string RedirectUri
    {
        get;
        set;
    } = string.Empty;

    public string AndroidRedirectUri
    {
        get;
        set;
    } = "myapp://auth";
}
