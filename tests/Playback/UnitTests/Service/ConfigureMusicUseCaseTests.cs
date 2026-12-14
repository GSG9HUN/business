using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.Models;
using MelodiasMario.Playback.Core.MusicSettings.UseCases;
using MelodiasMario.Playback.Core.Playback.Internal;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Service;

[Trait("Category", "Unit")]
public sealed class ConfigureMusicUseCaseTests
{
    private readonly Mock<IMusicSettingsRepository> _musicSettingsRepository = new(MockBehavior.Strict);
    private readonly Mock<IGuildSettingsAccess> _guildSettingsAccess = new(MockBehavior.Strict);
    private readonly Mock<IGuildPremiumAccess> _guildPremiumAccess = new(MockBehavior.Strict);

    [Fact]
    public async Task ShowReadsSettingsWithoutRequestingManagementPermission()
    {
        var settings = new GuildMusicControlSettingsRecord(false, 55);
        _musicSettingsRepository.Setup(repository => repository.GetAsync(123, default)).ReturnsAsync(settings);

        var result = await CreateUseCase().ExecuteAsync(123, 42, "show", default);

        Assert.False(result.Changed);
        Assert.Equal(settings, result.Settings);
        Assert.Null(result.Error);
        _guildSettingsAccess.VerifyNoOtherCalls();
        _guildPremiumAccess.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("dj-role <@&55>", 55)]
    [InlineData("dj-role clear", null)]
    public async Task RoleChangeChecksTheActorBeforeSaving(string arguments, int? role)
    {
        ulong? expected = (ulong?)role;
        _guildSettingsAccess.Setup(access => access.ReadAsync(123, 42, default))
            .ReturnsAsync(new GuildSettingsAccess("test", true, [new("55", "DJ")]));
        _guildPremiumAccess.Setup(access => access.IsPremiumAsync(123, 42, default)).ReturnsAsync(true);
        _musicSettingsRepository.Setup(repository => repository.SetDjRoleAsync(123, expected, default)).Returns(Task.CompletedTask);
        _musicSettingsRepository.Setup(repository => repository.GetAsync(123, default))
            .ReturnsAsync(new GuildMusicControlSettingsRecord(false, expected));

        var result = await CreateUseCase().ExecuteAsync(123, 42, arguments, default);

        Assert.True(result.Changed);
        Assert.Null(result.Error);
        _guildSettingsAccess.VerifyAll();
        _guildPremiumAccess.VerifyAll();
        _musicSettingsRepository.Verify(repository => repository.SetDjRoleAsync(123, expected, default), Times.Once);
    }

    [Fact]
    public async Task InvalidVoteSwitchNeverWrites()
    {
        var result = await CreateUseCase().ExecuteAsync(123, 42, "vote-skip maybe", default);

        Assert.False(result.Changed);
        Assert.Equal("InvalidGuildSettings", result.Error);
        _musicSettingsRepository.VerifyNoOtherCalls();
    }

    private ConfigureMusicUseCase CreateUseCase()
    {
        var updateGuildSettingsUseCase = new UpdateGuildSettingsUseCase(
            _guildSettingsAccess.Object, _guildPremiumAccess.Object, _musicSettingsRepository.Object, new SkipVoting());
        return new ConfigureMusicUseCase(_musicSettingsRepository.Object, updateGuildSettingsUseCase);
    }
}
