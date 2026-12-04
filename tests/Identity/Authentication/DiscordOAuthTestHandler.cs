using System.Net;
using System.Text;
using Xunit;

namespace MelodiasMario.Identity.Tests.Authentication;

internal sealed class DiscordOAuthTestHandler : HttpMessageHandler
{
    public int RequestCount
    {
        get;
        private set;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        RequestCount++;

        if (RequestCount == 1)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("https://discord.com/api/oauth2/token", request.RequestUri?.AbsoluteUri);

            var body = await request.Content!.ReadAsStringAsync(cancellationToken);

            Assert.Contains("code=fixture-code", body);
            Assert.Contains("grant_type=authorization_code", body);

            return JsonResponse("""{"access_token":"fixture-token"}""");
        }

        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
        Assert.Equal("fixture-token", request.Headers.Authorization?.Parameter);

        if (RequestCount == 2)
        {
            Assert.Equal("https://discord.com/api/users/@me", request.RequestUri?.AbsoluteUri);

            return JsonResponse("""{"id":"18446744073709551615","username":"fixture-user"}""");
        }

        Assert.Equal("https://discord.com/api/users/@me/guilds", request.RequestUri?.AbsoluteUri);

        return JsonResponse("""[{"id":"123","name":"fixture","permissions":"8","owner":true}]""");
    }

    private static HttpResponseMessage JsonResponse(string json)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
    }
}
