using API.Handlers.Auth;
using API.Requests.Auth;
using API.Responses.Auth;
using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Core.Authentication.UseCases;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;

namespace DC_bot_tests.UnitTests.API;

/// <summary>
/// Protects the existing public auth response while the implementation moves into Identity.
/// </summary>
[Trait("Category", "Unit")]
public sealed class AuthHandlerContractTests
{
    [Fact]
    public async Task Exchange_InvalidTicket_ReturnsUnauthorized()
    {
        var authTicketStore = new Mock<IAuthTicketStore>(MockBehavior.Strict);
        var tokenService = new Mock<ITokenService>(MockBehavior.Strict);
        var authSessionRepository = new Mock<IAuthSessionRepository>(MockBehavior.Strict);
        ulong userId = 0;

        authTicketStore.Setup(store => store.Consume("invalid", out userId)).Returns(false);

        var exchangeAuthTicketUseCase = new ExchangeAuthTicketUseCase(authTicketStore.Object, tokenService.Object, authSessionRepository.Object);

        var result = await AuthHandler.Exchange(
            new ExchangeRequest("invalid"),
            exchangeAuthTicketUseCase,
            CancellationToken.None);

        Assert.IsType<UnauthorizedHttpResult>(result);
    }

    [Fact]
    public async Task Exchange_ValidTicket_ReturnsExistingResponseType()
    {
        var authTicketStore = new Mock<IAuthTicketStore>(MockBehavior.Strict);
        var tokenService = new Mock<ITokenService>(MockBehavior.Strict);
        var authSessionRepository = new Mock<IAuthSessionRepository>(MockBehavior.Strict);
        ulong userId = 42;

        authTicketStore.Setup(store => store.Consume("ticket", out userId)).Returns(true);
        tokenService.Setup(service => service.CreateRefreshToken()).Returns("refresh");
        tokenService.Setup(service => service.HashRefreshToken("refresh")).Returns("hash");
        tokenService.Setup(service => service.CreateAccessToken(It.IsAny<Guid>(), userId)).Returns("access");
        authSessionRepository.Setup(repository => repository.CreateAsync(
            It.IsAny<Guid>(),
            userId,
            "hash",
            It.IsAny<DateTimeOffset>(),
            CancellationToken.None)).Returns(Task.CompletedTask);

        var exchangeAuthTicketUseCase = new ExchangeAuthTicketUseCase(authTicketStore.Object, tokenService.Object, authSessionRepository.Object);

        var result = await AuthHandler.Exchange(
            new ExchangeRequest("ticket"),
            exchangeAuthTicketUseCase,
            CancellationToken.None);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        var value = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var response = Assert.IsType<AuthSessionResponse>(value.Value);

        Assert.Equal(StatusCodes.Status200OK, status.StatusCode);
        Assert.Equal("access", response.AccessToken);
        Assert.Equal("refresh", response.RefreshToken);
        Assert.Equal(900, response.ExpiresInSeconds);
    }
}
