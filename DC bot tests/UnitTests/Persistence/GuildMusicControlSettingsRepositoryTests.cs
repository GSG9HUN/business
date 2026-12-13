using DC_bot.Interface.Service.Persistence.Guilds;
using DC_bot_tests.IntegrationTests.Persistence;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.Models;

namespace DC_bot_tests.UnitTests.Persistence;

[Trait("Category", "Integration")]
public sealed class GuildMusicControlSettingsRepositoryTests(QueueDatabaseFixture database) : IClassFixture<QueueDatabaseFixture>
{
    [Fact]
    public async Task DefaultsAndConcurrentChangesRemainIndependentAcrossGuilds()
    {
        var settings = database.Get<IMusicSettingsRepository>();
        Assert.Equal(new GuildMusicControlSettingsRecord(false, null), await settings.GetAsync(51));
        Assert.False(await settings.GetAutoplayAsync(51));

        await Task.WhenAll(settings.SetVoteSkipAsync(51, true), settings.SetDjRoleAsync(51, ulong.MaxValue),
            settings.SetAutoplayAsync(51, true));
        Assert.Equal(new GuildMusicControlSettingsRecord(true, ulong.MaxValue), await settings.GetAsync(51));
        Assert.True(await settings.GetAutoplayAsync(51));
        Assert.Equal(new GuildMusicControlSettingsRecord(false, null), await settings.GetAsync(52));
        Assert.False(await settings.GetAutoplayAsync(52));
        await settings.SetDjRoleAsync(51, null);
        Assert.Equal(new GuildMusicControlSettingsRecord(true, null), await settings.GetAsync(51));
    }

    [Fact]
    public async Task LeavingPreservesPreferredChannelsAndIdentityOwnedPremium()
    {
        var identity = database.Get<IGuildDataRepository>();
        var voice = database.Get<IPersistentVoiceRepository>();
        await identity.UpsertPremiumAsync(53, true, null);
        await voice.SetTwentyFourSevenSettingsAsync(53, true, 123, 456);
        await voice.SetTwentyFourSevenSettingsAsync(53, false, null, null);
        Assert.Equal(new TwentyFourSevenSettingsRecord(false, 123, 456), await voice.GetTwentyFourSevenSettingsAsync(53));
        Assert.True(await identity.IsPremiumAsync(53));
    }
}
