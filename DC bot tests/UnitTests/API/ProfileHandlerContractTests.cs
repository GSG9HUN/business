using System.Security.Claims;
using System.Text.Json;
using API.Handlers.Profile;
using API.Requests.Profile;
using API.Responses.Profile;
using MelodiasMario.Identity.Core.Profile;
using MelodiasMario.Identity.Core.Profile.Models;
using MelodiasMario.Identity.Core.Profile.UseCases;
using MelodiasMario.Identity.Core.Users;
using MelodiasMario.Identity.Core.Users.Models;
using MelodiasMario.Identity.Core.Users.UseCases;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;

namespace DC_bot_tests.UnitTests.API;

/// <summary>
/// Protects public profile payloads and status codes after extracting the Identity use cases.
/// </summary>
[Trait("Category", "Unit")]
public sealed class ProfileHandlerContractTests
{
    [Fact]
    public async Task GetMyProfile_UsesStringSnowflakeAndDisplayNameFallback()
    {
        var users = new Mock<IUserRepository>(MockBehavior.Strict);
        var now = DateTimeOffset.UtcNow;
        var user = new UserProfile(ulong.MaxValue, "fixture", null, "a_hash", now, now);

        users.Setup(item => item.GetUserAsync(ulong.MaxValue, CancellationToken.None))
            .ReturnsAsync(user);

        var context = CreateContext(ulong.MaxValue);
        var useCase = new GetCurrentUserUseCase(users.Object);

        var result = await ProfileHandler.GetMyProfile(context, useCase, CancellationToken.None);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        var value = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var response = Assert.IsType<ProfileUserResponse>(value.Value);

        Assert.Equal(200, status.StatusCode);
        Assert.Equal("18446744073709551615", response.DiscordUserId);
        Assert.Equal("fixture", response.DisplayName);
        Assert.Equal("https://cdn.discordapp.com/avatars/18446744073709551615/a_hash.gif?size=128", response.AvatarUrl);
        Assert.True(response.IsActive);
        Assert.True(response.IsDiscordConnected);
    }

    [Fact]
    public async Task GetProfile_MissingUser_ReturnsNotFoundWithoutCreatingSettings()
    {
        var users = new Mock<IUserRepository>(MockBehavior.Strict);
        var settings = new Mock<IProfileSettingsRepository>(MockBehavior.Strict);

        users.Setup(item => item.GetUserAsync(42, CancellationToken.None))
            .ReturnsAsync((UserProfile?)null);

        var useCase = new GetProfileUseCase(users.Object, settings.Object);

        var result = await ProfileHandler.GetProfile(CreateContext(42), useCase, CancellationToken.None);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);

        Assert.Equal(404, status.StatusCode);
        settings.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("en", "invalid", "Invalid theme value. Allowed values: dark, light, system.")]
    [InlineData("invalid", "dark", "Invalid language code. Allowed values: en, hu.")]
    public async Task UpdateSettings_InvalidPatch_PreservesBadRequestPayload(
        string language,
        string theme,
        string expectedError)
    {
        var repository = new Mock<IProfileSettingsRepository>(MockBehavior.Strict);
        var useCase = new UpdateProfileSettingsUseCase(repository.Object);
        var request = new UpdateProfileSettingsRequest(language, theme, null, null, null);

        var result = await ProfileHandler.UpdateSettings(
            CreateContext(42),
            request,
            useCase,
            CancellationToken.None);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        var value = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var payload = JsonSerializer.SerializeToElement(value.Value);

        Assert.Equal(400, status.StatusCode);
        Assert.Equal(expectedError, payload.GetProperty("ErrorMessage").GetString());
        repository.VerifyNoOtherCalls();
    }

    private static DefaultHttpContext CreateContext(ulong userId)
    {
        var context = new DefaultHttpContext();
        var identity = new ClaimsIdentity(new[] { new Claim("sub", userId.ToString()) }, "test");

        context.User = new ClaimsPrincipal(identity);

        return context;
    }
}
