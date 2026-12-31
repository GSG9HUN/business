using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Numerics;
using DSharpPlus.Entities;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.Identity.Contracts.Realtime;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.MobileGateway.Realtime.Listening;
using MelodiasMario.Playback.Host.Discord.Features.Guilds.Membership;
using Microsoft.AspNetCore.TestHost;
using Xunit;
using static MelodiasMario.InternalHttp.IntegrationTests.IdentityOwnerFixture;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class GuildMembershipSyncTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task OnlyUndelegatedPlaybackMayStartSync(bool playback, bool delegated)
    {
        await using var app = await StartAsync();
        using var client = app.GetTestClient();
        var actor = delegated ? new InternalActor(2, 3) : null;
        var token = playback ? InternalTokenIssuer.Create("playback", "identity", PlaybackKey, actor)
            : InternalTokenIssuer.Create("mobile-gateway", "identity", GatewayKey);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var result = await client.PostAsync("/internal/v1/identity/playback/memberships/3/begin", null);
        Assert.Equal(HttpStatusCode.Forbidden, result.StatusCode);
    }

    [Fact]
    public async Task IncompleteSnapshotDoesNotReachStorage()
    {
        await using var app = await StartAsync();
        using var client = app.GetTestClient();
        var token = InternalTokenIssuer.Create("playback", "identity", PlaybackKey);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var body = new GuildMembershipSnapshot("test", null, 123, new Dictionary<ulong, ulong> { [42] = 8 });
        using var result = await client.PutAsJsonAsync("/internal/v1/identity/playback/memberships/3/1", body);
        Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
    }

    [Fact]
    public void MembershipChangeTakesPrecedenceOverMetadataAndPremium()
    {
        var current = new GuildRealtimeRevision(4, "42", 2);
        Assert.Equal("GuildListChanged", UserRealtimeWorker.GuildChange(null, current));
        Assert.Null(UserRealtimeWorker.GuildChange(current, current));
        Assert.Equal("GuildMembershipChanged", UserRealtimeWorker.GuildChange(new(3, "", 1), current));
        Assert.Equal("GuildAccessChanged", UserRealtimeWorker.GuildChange(new(4, "", 2), current));
        Assert.Equal("GuildListChanged", UserRealtimeWorker.GuildChange(new(3, "42", 2), current));
    }

    [Fact]
    public void DiscordPermissionBitsAndShardOwnershipArePreserved()
    {
        Assert.Equal(3230784UL, DiscordRoster.PermissionMask(new DiscordPermissions(new BigInteger(3230784))));
        Assert.Equal(8UL, DiscordRoster.PermissionMask(new DiscordPermissions(new BigInteger(8))));
        Assert.True(GuildMembershipWorker.BelongsToShard(5UL << 22, 1, 4));
        Assert.False(GuildMembershipWorker.BelongsToShard(5UL << 22, 0, 4));
    }
}
