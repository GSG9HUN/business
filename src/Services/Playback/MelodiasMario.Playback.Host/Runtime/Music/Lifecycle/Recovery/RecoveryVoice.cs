using Lavalink4NET.Players;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>Ephemeral credentials. Never write these to storage, metrics or logs.</summary>
internal sealed class RecoveryVoice(string sessionId, string? endpoint, string? token)
{
    internal string SessionId { get; } = sessionId;
    internal string? Endpoint { get; } = endpoint;
    internal string? Token { get; } = token;

    internal static RecoveryVoice? Read(ILavalinkPlayer player) =>
        player is LavalinkPlayer sdk && !string.IsNullOrWhiteSpace(sdk.VoiceState.SessionId)
            ? new(sdk.VoiceState.SessionId, sdk.VoiceServer?.Endpoint, sdk.VoiceServer?.Token)
            : null;
}
