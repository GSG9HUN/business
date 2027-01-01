using System.Net.Http.Headers;
using System.Net;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.MobileGateway.Clients.Constants;
using MelodiasMario.Playback.Contracts.Owner.V1.Constants;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace MelodiasMario.MobileGateway.Clients;

/// <summary>
/// Provides a strongly typed HTTP client for submitting playback commands and polling for events.
/// </summary>
/// <param name="client"></param>
/// <param name="settings"></param>
public sealed class PlaybackCommandClient(HttpClient client, InternalClientSettings settings) : IPlaybackCommandBridge
{
    private const string ClientSection = "InternalClients";
    private const string ClientKey = "Key";
    private const string StatusOperation = "status";
    private const string EventsOperation = "events";

    /// <summary>
    /// Registers the PlaybackCommandClient and its dependencies in the provided service collection, configuring HTTP client settings and authentication for internal communication.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration.</param>
    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        var audiences = configuration.GetSection(ClientSection).GetChildren()
            .Where(item => !string.IsNullOrEmpty(item[ClientKey])).Select(item => item.Key).ToArray();

        InternalClientRegistration.EnsureDistinctKeys(configuration, audiences);

        var settings = InternalClientSettings.Read(configuration, InternalServiceNames.MobileGateway, InternalServiceNames.Playback);
        services.AddHttpClient(GatewayClientNames.PlaybackCommands, client =>
        {
            client.BaseAddress = settings.BaseAddress;
            client.Timeout = GatewayClientLimits.RequestTimeout;
            client.MaxResponseContentBufferSize = GatewayClientLimits.MaximumResponseBytes;
        })
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false
            })
            .AddHttpMessageHandler<OperationHeaderHandler>()
            .RedactLoggedHeaders(_ => true);

        services.AddSingleton(provider => new PlaybackOwnerTransport(provider.GetRequiredService<IHttpClientFactory>(), settings));
        services.AddScoped<IPlaybackCommandBridge>(provider => new PlaybackCommandClient(
            provider.GetRequiredService<IHttpClientFactory>().CreateClient(GatewayClientNames.PlaybackCommands), settings));
    }

    /// <summary>
    /// Submits a playback command to the Playback service, returning the resulting command contract.
    /// </summary>
    /// <param name="request">The playback command request.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The resulting command contract.</returns>
    public async Task<BotCommandContract> SubmitAsync(SubmitBotCommand request, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, PlaybackCommandRoutes.Root + PlaybackCommandRoutes.Commands);

        message.Headers.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme,
            settings.CreateToken(new InternalActor(request.UserId, request.GuildId))
        );
        message.Content = JsonContent.Create(request with
        {
            Key = request.Key ?? Guid.NewGuid().ToString("N")
        });

        using var response = await client.SendAsync(message, cancellationToken);

        return await ReadAsync<BotCommandContract>(response, HttpStatusCode.Accepted, cancellationToken);
    }

    /// <summary>
    /// Retrieves the status of a previously submitted playback command, returning null when the command is not found.
    /// </summary>
    /// <param name="commandId">The command ID.</param>
    /// <param name="userId">The user ID.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The status of the playback command.</returns>
    public async Task<BotCommandContract?> StatusAsync(string commandId, ulong userId, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(
            HttpMethod.Get,
            PlaybackCommandRoutes.Root + PlaybackCommandRoutes.Commands + "/" + Uri.EscapeDataString(commandId)
        );
        message.Headers.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme,
            settings.CreateToken(subject: userId)
        );

        Realtime.RealtimeMetrics.RecordOwnerRead(StatusOperation);

        using var response = await client.SendAsync(message, cancellationToken);
        return response.StatusCode == HttpStatusCode.NotFound
            ? null : await ReadAsync<BotCommandContract>(response, HttpStatusCode.OK, cancellationToken);
    }

    /// <summary>
    /// Polls for playback events from the Playback service, returning a page of events after the specified cursor position.
    /// </summary>
    /// <param name="guildId">The guild ID.</param>
    /// <param name="after">The cursor position.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The page of playback events.</returns>
    public async Task<PlaybackEventPage> PollAsync(ulong guildId, long? after, CancellationToken cancellationToken)
    {
        var path = $"{PlaybackCommandRoutes.Root}{PlaybackCommandRoutes.Events}?guildId={guildId}"
            + (after is null ? "" : $"&after={after}");
        using var message = new HttpRequestMessage(HttpMethod.Get, path);
        message.Headers.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme,
            settings.CreateToken()
        );

        Realtime.RealtimeMetrics.RecordOwnerRead(EventsOperation);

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
