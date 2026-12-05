namespace MelodiasMario.Identity.Infrastructure.Authentication;

/// <summary>
/// Configuration for mobile access token signing.
/// </summary>
public sealed class AppAuthOptions
{
    public string SigningKey
    {
        get;
        set;
    } = string.Empty;

    public string Issuer
    {
        get;
        set;
    } = string.Empty;

    public string Audience
    {
        get;
        set;
    } = string.Empty;
}
