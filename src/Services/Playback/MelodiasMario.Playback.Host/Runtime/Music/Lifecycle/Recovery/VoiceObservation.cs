using System.Text.Json.Nodes;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>Short-lived Discord cache observation. Never log voice session identifiers.</summary>
internal sealed class VoiceObservation(ulong? channelId, string? sessionId)
{
    private ulong? ChannelId => channelId;
    private string? SessionId => sessionId;

    internal bool Unchanged(VoiceObservation other) =>
        other.ChannelId == channelId && other.SessionId == sessionId;

    internal VoiceEvidence Compare(ulong target, bool registered, bool? sdkConnected,
        ulong? sdkChannel, RecoveryVoice? credentials, RemotePlayerState remote, JsonObject? player)
    {
        var voice = player?["voice"];
        var remoteId = voice?["sessionId"]?.GetValue<string>();
        var remoteChannel = voice?["channelId"]?.ToString();
        return new VoiceEvidence(
            remote,
            registered,
            sdkConnected,
            sdkChannel.HasValue ? sdkChannel == target : null,
            channelId.HasValue ? channelId == target : null,
            remoteChannel is null ? null : remoteChannel == target.ToString(),
            Same(sessionId, credentials?.SessionId),
            Same(remoteId, credentials?.SessionId),
            Same(sessionId, remoteId),
            !string.IsNullOrWhiteSpace(credentials?.SessionId) &&
            !string.IsNullOrWhiteSpace(credentials.Endpoint) &&
            !string.IsNullOrWhiteSpace(credentials.Token));
    }

    private static bool? Same(string? left, string? right) =>
        string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right) ? null : left == right;
}
