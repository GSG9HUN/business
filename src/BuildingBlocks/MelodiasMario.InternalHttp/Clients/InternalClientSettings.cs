using Microsoft.Extensions.Configuration;
using MelodiasMario.InternalHttp.Security;

namespace MelodiasMario.InternalHttp.Clients;

public sealed class InternalClientSettings
{
    private InternalClientSettings(Uri baseAddress, string caller, string audience, byte[] key)
    {
        BaseAddress = baseAddress;
        Caller = caller;
        Audience = audience;
        Key = key;
    }

    public Uri BaseAddress { get; }
    internal string Caller { get; }
    internal string Audience { get; }
    internal byte[] Key { get; }

    public static InternalClientSettings Read(IConfiguration configuration, string caller, string audience)
    {
        var section = configuration.GetSection($"InternalClients:{audience}");
        if (!Uri.TryCreate(section["BaseAddress"], UriKind.Absolute, out var address)
            || (address.Scheme != Uri.UriSchemeHttps
                && !(address.Scheme == Uri.UriSchemeHttp && configuration.GetValue<bool>("InternalClients:AllowInsecureHttp")))
            || string.IsNullOrEmpty(address.Host) || address.UserInfo.Length != 0
            || address.AbsolutePath != "/" || address.Query.Length != 0 || address.Fragment.Length != 0)
            throw new InvalidOperationException($"Invalid service origin at {section.Path}:BaseAddress.");

        return new InternalClientSettings(address, caller, audience,
            InternalTokenIssuer.ReadKey(section["Key"], $"{section.Path}:Key"));
    }
}
