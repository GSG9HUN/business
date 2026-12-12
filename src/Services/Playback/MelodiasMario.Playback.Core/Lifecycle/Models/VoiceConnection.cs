namespace MelodiasMario.Playback.Core.Lifecycle.Models;

/// <summary>Remote readiness evidence applies only to the same node, voice session and channel.</summary>
public sealed record VoiceConnection(string? NodeSessionId, ulong GuildId, string? VoiceSessionId, ulong ChannelId)
{
    public async Task<bool> ConfirmAsync(IPlaybackRecoveryProbe probe, Func<VoiceConnection?> current,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(NodeSessionId) || string.IsNullOrWhiteSpace(VoiceSessionId) || ChannelId == 0)
        {
            return false;
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(2));
        var connected = await probe.IsVoiceConnectedAsync(NodeSessionId, GuildId, VoiceSessionId, ChannelId, deadline.Token)
            .ConfigureAwait(false);
        deadline.Token.ThrowIfCancellationRequested();
        return connected && this == current();
    }
}
