namespace MelodiasMario.InternalHttp.Constants;

/// <summary>Identifies internal callers and audiences in service credentials.</summary>
public static class InternalServiceNames
{
    /// <summary>The playback owner.</summary>
    public const string Playback = "playback";

    /// <summary>Playback acting on behalf of a mobile user.</summary>
    public const string MobilePlayback = "playback-mobile";

    /// <summary>The mobile gateway.</summary>
    public const string MobileGateway = "mobile-gateway";

    /// <summary>The identity owner.</summary>
    public const string Identity = "identity";

    /// <summary>The discovery owner.</summary>
    public const string Discovery = "discovery";

    /// <summary>The playlist owner.</summary>
    public const string Playlists = "playlists";
}
