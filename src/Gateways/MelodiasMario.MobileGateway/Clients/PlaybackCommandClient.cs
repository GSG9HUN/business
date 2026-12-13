using System.Net;
using System.Net.Http.Headers;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playback.Contracts.BotCommands.V1;

namespace MelodiasMario.MobileGateway.Clients;

public sealed class PlaybackCommandClient(HttpClient client, InternalClientSettings settings) : IPlaybackCommandBridge
{
    private const string Root = "/internal/v1/playback";

    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        var audiences = configuration.GetSection("InternalClients").GetChildren()
            .Where(item => !string.IsNullOrEmpty(item["Key"])).Select(item => item.Key).ToArray();
        InternalClientRegistration.EnsureDistinctKeys(configuration, audiences);
        var settings = InternalClientSettings.Read(configuration, "mobile-gateway", "playback");
        services.AddHttpClient("PlaybackCommands", client =>
        {
            client.BaseAddress = settings.BaseAddress;
            client.Timeout = TimeSpan.FromSeconds(10);
            client.MaxResponseContentBufferSize = 16 * 1024 * 1024;
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false
        }).RedactLoggedHeaders(_ => true);
        services.AddSingleton(provider => new PlaybackOwnerTransport(provider.GetRequiredService<IHttpClientFactory>(), settings));
        services.AddScoped<IPlaybackCommandBridge>(provider => new PlaybackCommandClient(
            provider.GetRequiredService<IHttpClientFactory>().CreateClient("PlaybackCommands"), settings));
    }

    public async Task<BotCommandContract> SubmitAsync(SubmitBotCommand request, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, Root + "/commands");
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer",
            settings.CreateToken(new InternalActor(request.UserId, request.GuildId)));
        message.Content = JsonContent.Create(request with
        {
            Key = request.Key ?? Guid.NewGuid().ToString("N")
        });
        using var response = await client.SendAsync(message, cancellationToken);
        return await ReadAsync<BotCommandContract>(response, HttpStatusCode.Accepted, cancellationToken);
    }

    public async Task<BotCommandContract?> StatusAsync(string commandId, ulong userId, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Get, Root + "/commands/" + Uri.EscapeDataString(commandId));
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.CreateToken(subject: userId));
        using var response = await client.SendAsync(message, cancellationToken);
        return response.StatusCode == HttpStatusCode.NotFound
            ? null : await ReadAsync<BotCommandContract>(response, HttpStatusCode.OK, cancellationToken);
    }

    public async Task<PlaybackEventPage> PollAsync(ulong guildId, long? after, CancellationToken cancellationToken)
    {
        var path = $"{Root}/events?guildId={guildId}" + (after is null ? "" : $"&after={after}");
        using var message = new HttpRequestMessage(HttpMethod.Get, path);
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.CreateToken());
        using var response = await client.SendAsync(message, cancellationToken);
        return await ReadAsync<PlaybackEventPage>(response, HttpStatusCode.OK, cancellationToken);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, HttpStatusCode expected, CancellationToken cancellationToken)
    {
        if (response.StatusCode != expected)
        {
            throw new HttpRequestException("Unexpected Playback response.", null, response.StatusCode);
        }

        return await response.Content.ReadFromJsonAsync<T>(cancellationToken)
            ?? throw new HttpRequestException("Missing Playback response.");
    }
}
