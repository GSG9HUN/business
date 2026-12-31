namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

internal enum RemotePlayerState
{
    Unknown,
    Missing,
    Connected,
    Disconnected
}

/// <summary>Only comparison results may cross the diagnostics boundary.</summary>
internal readonly record struct VoiceEvidence(
    RemotePlayerState Remote,
    bool Registered,
    bool? SdkConnected,
    bool? SdkChannelMatch,
    bool? DiscordChannelMatch,
    bool? RemoteChannelMatch,
    bool? DiscordSessionMatch,
    bool? RemoteSessionMatch,
    bool? DiscordRemoteSessionMatch,
    bool CredentialsComplete,
    bool DiscordAbsent = false);

internal readonly record struct RecoveryDecision(Repair Action, string Reason, VoiceEvidence Evidence);

internal readonly record struct RecoveryScope(long? Generation, long Connection, long Gateway, ulong Channel);

/// <summary>Single writer under the guild gate. Uncertainty never counts as confirmed loss.</summary>
internal sealed class PlayerRecoveryWindow(TimeProvider clock)
{
    private static readonly TimeSpan ObservationDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan RepairGrace = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan LossDeadline = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan MaximumSampleGap = TimeSpan.FromSeconds(15);

    private RecoveryScope? _scope;
    private long? _lost;
    private long? _lastSample;
    private long? _repair;
    private string? _repairResult;
    private bool _refreshRequested;

    internal void RecordRefresh(bool received)
    {
        _refreshRequested = true;
        if (received)
        {
            _repair = null;
            _repairResult = null;
            return;
        }

        RecordRepair("VoiceEventsUnavailable");
    }

    internal void Reset()
    {
        _refreshRequested = false;
        _lost = null;
        _lastSample = null;
        _repair = null;
        _repairResult = null;
    }

    internal void RecordRepair(string result)
    {
        _repair = clock.GetTimestamp();
        _repairResult = result;
    }

    internal RecoveryDecision Evaluate(RecoveryScope scope, VoiceEvidence state)
    {
        var now = clock.GetTimestamp();
        if (_scope != scope || (_lastSample is { } last && clock.GetElapsedTime(last, now) > MaximumSampleGap))
        {
            Reset();
            _scope = scope;
        }

        if (state.Remote == RemotePlayerState.Unknown)
        {
            Reset();
            return new(Repair.Waiting, "RemoteStateUnknown", state);
        }

        if (state.Remote == RemotePlayerState.Connected)
        {
            Reset();
            return Connected(state);
        }

        if (state.DiscordChannelMatch == false)
        {
            // Moving a bot out of a different observed channel is not a repair.
            Reset();
            return new(Repair.Waiting, "DiscordChannelMismatch", state);
        }

        // Cold start has no local generation to tear down. Do not overwrite an orphan.
        if (scope.Generation is null)
        {
            Reset();
            return state.Remote == RemotePlayerState.Missing
                ? new(Repair.Rejoin, "ConfirmedAbsentOnStartup", state)
                : new(Repair.Waiting, "UnownedRemotePlayer", state);
        }

        _lastSample = now;
        _lost ??= now;
        var elapsed = clock.GetElapsedTime(_lost.Value, now);
        if (elapsed < ObservationDelay)
        {
            return new(Repair.Waiting, "ConfirmRemoteLoss", state);
        }

        if (_repair is { } sent && clock.GetElapsedTime(sent, now) < RepairGrace)
        {
            return new(Repair.Waiting, "AwaitRepairConfirmation", state);
        }

        var blocked = state switch
        {
            { Registered: false } => "SdkRegistrationMissing",
            { SdkChannelMatch: not true } => "SdkChannelMismatch",
            { DiscordAbsent: true } => "DiscordVoiceAbsent",
            { DiscordChannelMatch: null } => "DiscordChannelUnknown",
            { DiscordSessionMatch: not true } => "DiscordCredentialsUnconfirmed",
            { CredentialsComplete: false } => "VoiceCredentialsIncomplete",
            _ => null
        };

        if (_repair is null && blocked is null)
        {
            return new(Repair.Restore, "RepairWithCurrentVoice", state);
        }

        if (!_refreshRequested && state.Registered && state.SdkChannelMatch == true)
        {
            return new(Repair.RefreshVoice, blocked ?? "PreviousVoiceRepairFailed", state);
        }

        if (state.DiscordChannelMatch is null && !state.DiscordAbsent)
        {
            // Unknown is never permission to destroy a player. Allow a later credential retry.
            if (_repair is { } previous && clock.GetElapsedTime(previous, now) >= TimeSpan.FromSeconds(30))
            {
                Reset();
            }

            return new(Repair.Waiting, "DiscordChannelUnknown", state);
        }

        var reason = _repairResult ?? blocked!;
        return elapsed >= LossDeadline
            ? new(Repair.Rejoin, $"ConfirmedLossAfter{reason}", state)
            : new(Repair.Waiting, reason, state);
    }

    private static RecoveryDecision Connected(VoiceEvidence state)
    {
        var reason = state switch
        {
            { Registered: false } => "SdkRegistrationMissing",
            { SdkChannelMatch: not true } => "SdkChannelMismatch",
            { DiscordChannelMatch: not true } => "DiscordChannelUnconfirmed",
            { RemoteChannelMatch: false } => "RemoteChannelMismatch",
            { DiscordSessionMatch: not true } => "DiscordSessionUnconfirmed",
            { RemoteSessionMatch: not true } => "RemoteSessionUnconfirmed",
            _ => null
        };

        return reason is null
            ? new(Repair.Healthy, "RemoteConnected", state)
            : new(Repair.Waiting, reason, state);
    }
}
