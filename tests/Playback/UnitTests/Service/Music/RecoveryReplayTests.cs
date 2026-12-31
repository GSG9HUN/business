namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

public sealed class RecoveryReplayTests
{
    [Fact]
    public async Task DelayedEndForSameTrackCannotConsumeRepeatedOccurrence()
    {
        var fx = new PlaybackControlFixture();
        var session = await fx.StartAsync();
        var original = fx.Sessions.BoundAttempt(session)!.Value;
        var replacement = fx.StartAttempt(session);
        var dispatched = new TaskCompletionSource<Guid>(TaskCreationOptions.RunContinuationsAsynchronously);

        Task Callback(Guid id, long row)
        {
            dispatched.SetResult(id);
            return Task.CompletedTask;
        }

        Assert.False(fx.Sessions.TryEndAttempt(session, original.Id, original.Encoded, Callback));
        Assert.Equal(replacement, fx.Sessions.GetReadyAttemptId(session));

        var accepted = 0;

        Parallel.For(0, 32, _ =>
        {
            if (fx.Sessions.TryEndAttempt(session, replacement, "track", Callback))
            {
                Interlocked.Increment(ref accepted);
            }
        });
        Assert.Equal(1, accepted);
        Assert.Equal(replacement, await dispatched.Task.WaitAsync(TimeSpan.FromSeconds(3)));
    }
}
