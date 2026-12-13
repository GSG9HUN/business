using DC_bot.Repositories.MobileApps;
using DC_bot.Repositories.MobileAppUserSettings;
using DC_bot_tests.IntegrationTests.Persistence;
using MelodiasMario.Identity.Core.Authentication.Models;
using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Core.Profile.Models;

namespace DC_bot_tests.IntegrationTests;

/// <summary>Protects the baseline API until its local subscription and login paths are removed.</summary>
[Trait("Category", "Integration")]
public sealed class LegacyGuildMembershipTests(QueueDatabaseFixture database) : IClassFixture<QueueDatabaseFixture>
{
    [Fact]
    public async Task RepeatLoginPreservesPreferencesAndRemovesLostGuildAccessFromFanout()
    {
        var users = database.Get<MobileAppUserRepository>();
        var settings = database.Get<MobileAppUserSettingsRepository>();
        var subscriptions = database.Get<MobileRealtimeMembershipRepository>();
        var login = new LegacyLoginUserRepository(users, settings);
        var identity = new DiscordLoginIdentity(new DiscordLoginUser(42, "first", null, "avatar"),
            [new DiscordLoginGuild(123, "Guild", "icon", 8, true), new DiscordLoginGuild(456, "Unknown", null, 0, false)]);
        await database.Get<IGuildRepository>().EnsureGuildExistsAsync(123);

        await login.SynchronizeAsync(identity, default);
        await subscriptions.UpsertGuildMembershipAsync("connection", 42, 123);
        var guild = Assert.Single(await users.GetGuildsForUserAsync(42));
        Assert.Equal(123UL, guild.GuildId);
        Assert.Equal(8UL, guild.Permissions);
        Assert.True(guild.IsOwner);
        Assert.Equal("avatar", (await users.GetUserAsync(42))!.AvatarHash);
        Assert.Equal(42UL, Assert.Single(await subscriptions.GetAuthorizedSubscribedUserIdsAsync(123)));
        await settings.PatchAsync(42, new ProfileSettingsPatch("hu", "dark", null, null, false));

        await login.SynchronizeAsync(identity with
        {
            User = identity.User with
            {
                Username = "second",
                Avatar = null
            },
            Guilds = []
        }, default);

        var profile = await users.GetUserAsync(42);
        Assert.NotNull(profile);
        Assert.Equal("second", profile.Username);
        Assert.Null(profile.AvatarHash);
        var preferences = await settings.GetOrCreateAsync(42);
        Assert.Equal("hu", preferences.LanguageCode);
        Assert.Equal("dark", preferences.Theme);
        Assert.Empty(await users.GetGuildsForUserAsync(42));
        Assert.Empty(await subscriptions.GetAuthorizedSubscribedUserIdsAsync(123));
    }
}
