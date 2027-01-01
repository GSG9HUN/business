namespace MelodiasMario.Playback.Infrastructure.Lavalink.Connections.Constants;

/// <summary>Shares session routing and player command deadlines between Lavalink transports.</summary>
internal static class LavalinkProtocol
{
    internal const string SessionPath = "/v4/sessions/";
    internal const string PlayersPath = "/players";
    internal static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(5);
}
