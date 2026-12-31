using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;
using MelodiasMario.Playback.Tests.Fixtures;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

public sealed class PlayerRecoveryWindowTests
{
    private static readonly RecoveryScope Scope = new(1, 1, 1, 12);
    private static readonly VoiceEvidence Lost = new(RemotePlayerState.Disconnected,
        true, false, true, true, true, true, true, true, true);

    [Fact]
    public void RepeatedConnectedMismatchesNeverAuthorizeCleanup()
    {
        var time = new RecoveryTestClock();
        var window = new PlayerRecoveryWindow(time);
        var connected = Lost with
        {
            Remote = RemotePlayerState.Connected,
            SdkConnected = true
        };
        foreach (var changed in new[]
        {
            connected with { DiscordSessionMatch = false },
            connected with { RemoteSessionMatch = false },
            connected with { SdkChannelMatch = false },
            connected with { DiscordChannelMatch = null },
            connected with { RemoteChannelMatch = false },
            connected with { Registered = false }
        })
        {
            for (var i = 0; i < 10; i++)
            {
                Assert.Equal(Repair.Waiting, window.Evaluate(Scope, changed).Action);
                time.Seconds += 5;
            }

            Assert.Equal(Repair.Healthy, window.Evaluate(Scope, connected).Action);
        }
    }

    [Fact]
    public void LateCredentialsGetAnIndependentRepairDeadline()
    {
        var time = new RecoveryTestClock();
        var window = new PlayerRecoveryWindow(time);
        var stale = Lost with
        {
            DiscordSessionMatch = false
        };
        Assert.Equal(Repair.Waiting, window.Evaluate(Scope, stale).Action);
        time.Advance(10);
        Assert.Equal(Repair.RefreshVoice, window.Evaluate(Scope, stale).Action);
        time.Advance(5);
        window.RecordRefresh(true);
        Assert.Equal(Repair.Restore, window.Evaluate(Scope, Lost).Action);
        window.RecordRepair("VoiceRepairSent");
        time.Seconds += 9;
        Assert.Equal(Repair.Waiting, window.Evaluate(Scope, Lost).Action);
        time.Seconds++;
        Assert.Equal(Repair.Rejoin, window.Evaluate(Scope, Lost).Action);
    }

    [Fact]
    public void NewGatewayNodeGenerationOrDestinationDiscardsPreviousLoss()
    {
        var gateway = new GatewaySessions();
        Assert.Equal(1, gateway.Created());
        foreach (var changed in new[]
        {
            Scope with { Gateway = gateway.Created() },
            Scope with { Generation = 2 },
            Scope with { Connection = 2 },
            Scope with { Channel = 33 }
        })
        {
            var time = new RecoveryTestClock();
            var window = new PlayerRecoveryWindow(time);
            window.Evaluate(Scope, Lost);
            time.Seconds = 10;
            window.Evaluate(Scope, Lost);
            window.RecordRepair("VoiceRepairRejected");
            time.Seconds = 21;
            Assert.Equal("ConfirmRemoteLoss", window.Evaluate(changed, Lost).Reason);
        }
    }

    [Fact]
    public void UnknownStateAndLongGapsEraseLossEvidence()
    {
        var time = new RecoveryTestClock();
        var window = new PlayerRecoveryWindow(time);
        window.Evaluate(Scope, Lost);
        time.Seconds = 10;
        window.Evaluate(Scope, Lost with
        {
            Remote = RemotePlayerState.Unknown
        });
        time.Seconds = 20;
        Assert.Equal("ConfirmRemoteLoss", window.Evaluate(Scope, Lost).Reason);
        time.Seconds = 60;
        Assert.Equal("ConfirmRemoteLoss", window.Evaluate(Scope, Lost).Reason);
    }

    [Fact]
    public void MissingObservationAllowsRefreshButNeverAuthorizesCleanup()
    {
        var time = new RecoveryTestClock();
        var window = new PlayerRecoveryWindow(time);
        var unknown = Lost with
        {
            DiscordChannelMatch = null,
            DiscordSessionMatch = null
        };
        var requests = 0;
        for (var pass = 0; pass < 16; pass++)
        {
            var action = window.Evaluate(Scope, unknown).Action;
            if (action == Repair.RefreshVoice)
            {
                requests++;
                window.RecordRefresh(false);
            }
            else
            {
                Assert.Equal(Repair.Waiting, action);
            }
            time.Advance(5);
        }
        Assert.Equal(2, requests);
    }

    [Fact]
    public void ExplicitChannelMoveNeverRequestsVoiceOrCleanup()
    {
        var time = new RecoveryTestClock();
        var window = new PlayerRecoveryWindow(time);
        for (var i = 0; i < 8; i++)
        {
            var verdict = window.Evaluate(Scope, Lost with
            {
                DiscordChannelMatch = false
            });
            Assert.Equal(Repair.Waiting, verdict.Action);
            Assert.Equal("DiscordChannelMismatch", verdict.Reason);
            time.Advance(5);
        }
    }

    [Fact]
    public void ConfirmedAbsenceStillGetsARefreshBeforeEscalating()
    {
        var time = new RecoveryTestClock();
        var window = new PlayerRecoveryWindow(time);
        var absent = Lost with
        {
            DiscordChannelMatch = null,
            DiscordAbsent = true
        };
        window.Evaluate(Scope, absent);
        time.Advance(5);
        Assert.Equal(Repair.RefreshVoice, window.Evaluate(Scope, absent).Action);
        window.RecordRefresh(false);
        time.Advance(15);
        Assert.Equal(Repair.Rejoin, window.Evaluate(Scope, absent).Action);
    }
}
