using MelodiasMario.InternalHttp.Security;
using Microsoft.Extensions.Configuration;

namespace MelodiasMario.InternalHttp.Clients;

/// <summary>
/// Holds the configured destination origin and its dedicated internal signing credential.
/// </summary>
public sealed class InternalClientSettings
{
    private InternalClientSettings(Uri baseAddress, string caller, string audience, byte[] key)
    {
        BaseAddress = baseAddress;
        Caller = caller;
        Audience = audience;
        Key = key;
    }

    public Uri BaseAddress
    {
        get;
    }

    internal string Caller
    {
        get;
    }
    internal string Audience
    {
        get;
    }
    internal byte[] Key
    {
        get;
    }

    /// <summary>Signs a service, user-only or guild-scoped request without exposing the destination key.</summary>
    public string CreateToken(InternalActor? actor = null, ulong? subject = null)
    {
        return InternalTokenIssuer.Create(Caller, Audience, Key, actor, subject);
    }

    public static InternalClientSettings Read(
        IConfiguration configuration,
        string caller,
        string audience,
        string? configurationName = null)
    {
        var section = configuration.GetSection($"InternalClients:{configurationName ?? audience}");

        if (!Uri.TryCreate(section["BaseAddress"], UriKind.Absolute, out var address)
            || !IsAllowedOrigin(address, configuration))
        {
            throw new InvalidOperationException($"Invalid service origin at {section.Path}:BaseAddress.");
        }

        var key = InternalTokenIssuer.ReadKey(section["Key"], $"{section.Path}:Key");

        return new InternalClientSettings(address, caller, audience, key);
    }

    private static bool IsAllowedOrigin(Uri address, IConfiguration configuration)
    {
        var isAllowedScheme = address.Scheme == Uri.UriSchemeHttps
            || (address.Scheme == Uri.UriSchemeHttp
                && configuration.GetValue<bool>("InternalClients:AllowInsecureHttp"));

        return isAllowedScheme
            && !string.IsNullOrEmpty(address.Host)
            && address.UserInfo.Length == 0
            && address.AbsolutePath == "/"
            && address.Query.Length == 0
            && address.Fragment.Length == 0;
    }
}
