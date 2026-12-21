using MelodiasMario.MobileGateway.Public.Realtime;
using MelodiasMario.MobileGateway.Public.Realtime.Listening;
using Xunit;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class RealtimeTopicTests
{
    [Fact]
    public void DevicesOfOneAccountCanLeaveDifferentGuildTopicsIndependently()
    {
        var subscriptions = new PlaybackSubscriptions();
        subscriptions.Join(123, "screen", 7, 42, [RealtimeTopic.Queue]);
        subscriptions.Join(123, "foreground", 7, 42, [RealtimeTopic.Playback]);

        Assert.True(subscriptions.HasSubscribers(123, RealtimeTopic.Queue));
        Assert.False(subscriptions.HasSubscribers(456, RealtimeTopic.Queue));
        subscriptions.Leave("screen");
        Assert.False(subscriptions.HasSubscribers(123, RealtimeTopic.Queue));
        Assert.True(subscriptions.HasSubscribers(123, RealtimeTopic.Playback));
        subscriptions.Leave("foreground");
        Assert.False(subscriptions.HasSubscribers(123, RealtimeTopic.Playback));
    }

    [Fact]
    public void UserStreamsAreScopedByTopicAndDeduplicatedAcrossDevices()
    {
        var subscriptions = new UserRealtimeSubscriptions();
        subscriptions.Join("phone", 42, [RealtimeTopic.Favorites]);
        subscriptions.Join("tablet", 42, [RealtimeTopic.Favorites]);
        subscriptions.Join("other", 43, [RealtimeTopic.Guilds]);

        Assert.Equal(42UL, Assert.Single(subscriptions.ActiveUsers(RealtimeTopic.Favorites)));
        Assert.Equal(43UL, Assert.Single(subscriptions.ActiveUsers(RealtimeTopic.Guilds)));
        subscriptions.Leave("phone");
        Assert.Equal(42UL, Assert.Single(subscriptions.ActiveUsers(RealtimeTopic.Favorites)));
    }
}
