using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Core.Authentication.Models;
using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Persistence.Guilds;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MelodiasMario.Identity.Tests.Persistence;

public sealed class GuildMembershipTests(IdentityDatabaseFixture fixture) : IClassFixture<IdentityDatabaseFixture>
{
    [Fact]
    public async Task InstallAndRemove_ReconcileOnlyRegisteredMembers_AndFenceStaleWrites()
    {
        const ulong guild = 808070, member = 808071, outsider = 808072, unknown = 808073;
        var ct = CancellationToken.None;
        using var scope = fixture.CreateScope();
        var login = scope.ServiceProvider.GetRequiredService<ILoginUserRepository>();
        var access = scope.ServiceProvider.GetRequiredService<IGuildAccessRepository>();
        var store = scope.ServiceProvider.GetRequiredService<GuildMembershipStore>();
        var revisions = scope.ServiceProvider.GetRequiredService<GuildRealtimeRevisionReader>();
        var identity = new DiscordLoginIdentity(new DiscordLoginUser(member, "member", null, null),
            [new DiscordLoginGuild(guild, "guild", null, 8, true)]);
        await login.SynchronizeAsync(identity, ct);
        await login.SynchronizeAsync(new DiscordLoginIdentity(new DiscordLoginUser(outsider, "other", null, null), []), ct);
        Assert.False(await access.HasGuildAccessAsync(member, guild, ct));

        var roster = new Dictionary<ulong, ulong> { [member] = 8, [unknown] = 0 };
        var first = await store.BeginAsync(guild, ct);
        Assert.True(await store.ReplaceAsync(guild, first, "guild", null, member, roster, ct));
        Assert.False(await access.HasGuildAccessAsync(unknown, guild, ct));
        Assert.False(await access.HasGuildAccessAsync(outsider, guild, ct));
        var row = await access.GetGuildForUserAsync(member, guild, ct);
        Assert.True(row!.IsOwner);
        Assert.Equal(8UL, row.Permissions);

        var versions = await revisions.ReadAsync([member, outsider], ct);
        Assert.Equal(1L, versions[member].MembershipVersion);
        Assert.Equal(0L, versions[outsider].MembershipVersion);
        Assert.True(await store.ReplaceAsync(guild, await store.BeginAsync(guild, ct), "guild", null, member, roster, ct));
        Assert.Equal(versions[member], (await revisions.ReadAsync([member], ct))[member]);
        Assert.True(await store.ReplaceAsync(guild, await store.BeginAsync(guild, ct), "renamed", null, member, roster, ct));
        var renamed = (await revisions.ReadAsync([member], ct))[member];
        Assert.Equal(1L, renamed.MembershipVersion);
        Assert.True(renamed.Version > versions[member].Version);

        var old = await store.BeginAsync(guild, ct);
        var removal = await store.BeginAsync(guild, ct);
        Assert.True(await store.RemoveAsync(guild, removal, ct));
        Assert.False(await store.ReplaceAsync(guild, old, "stale", null, member, roster, ct));
        await login.SynchronizeAsync(identity, ct);
        Assert.False(await access.HasGuildAccessAsync(member, guild, ct));
        Assert.Equal(2L, (await revisions.ReadAsync([member], ct))[member].MembershipVersion);
        Assert.True(await store.ReplaceAsync(guild, await store.BeginAsync(guild, ct), "rejoined", null, member, roster, ct));
        Assert.False(await store.RemoveAsync(guild, removal, ct));
        Assert.True(await access.HasGuildAccessAsync(member, guild, ct));
    }
}
