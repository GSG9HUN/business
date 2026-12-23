using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace MelodiasMario.InternalHttp.IntegrationTests;

internal static class MobileHubFixture
{
    internal static async Task<IReadOnlyList<(string Target, JsonElement Payload)>> ReceiveGuildEventsAsync(
        WebApplication gateway, int count, string? topics = null, string? updateAfterFirst = null, string? recoverAfterFirst = null)
    {
        const char recordSeparator = '\u001e';
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        var ct = timeout.Token;
        var client = gateway.GetTestServer().CreateWebSocketClient();
        var query = topics is null ? "" : "&topics=" + Uri.EscapeDataString(topics);

        using var socket = await client.ConnectAsync(new Uri("ws://localhost/hubs/mobile?access_token=" + MobileGatewayFixture.Token() + query), ct);

        await SendAsync("""{"protocol":"json","version":1}""");

        var buffer = new byte[16384];
        var handshake = await socket.ReceiveAsync(buffer.AsMemory(), ct);

        Assert.StartsWith("{}", Encoding.UTF8.GetString(buffer, 0, handshake.Count));

        await SendAsync("""{"type":1,"invocationId":"1","target":"JoinGuildAsync","arguments":["123"]}""");

        var events = new List<(string Target, JsonElement Payload)>();
        using var pending = new MemoryStream();

        while (events.Count < count)
        {
            var response = await socket.ReceiveAsync(buffer.AsMemory(), ct);
            Assert.Equal(WebSocketMessageType.Text, response.MessageType);

            var start = 0;
            for (var index = 0; index < response.Count; index++)
            {
                if (buffer[index] != recordSeparator)
                {
                    continue;
                }

                pending.Write(buffer, start, index - start);
                start = index + 1;

                using var document = JsonDocument.Parse(pending.ToArray());

                pending.SetLength(0);
                var message = document.RootElement;

                Assert.False(message.TryGetProperty("error", out _), message.GetRawText());

                if (message.GetProperty("type").GetInt32() != 1)
                {
                    continue;
                }

                var payload = message.GetProperty("arguments")[0];
                Assert.Equal("123", payload.GetProperty("guildId").GetString());

                events.Add((message.GetProperty("target").GetString()!, payload.Clone()));

                if (events.Count == 1 && recoverAfterFirst is not null)
                {
                    await SendAsync(JsonSerializer.Serialize(new
                    {
                        type = 1,
                        invocationId = "recover",
                        target = "RequestSnapshotAsync",
                        arguments = new[] { "123", recoverAfterFirst }
                    }));
                }

                if (events.Count == 1 && updateAfterFirst is not null)
                {
                    await SendAsync(JsonSerializer.Serialize(new
                    {
                        type = 1,
                        invocationId = "2",
                        target = "UpdateSubscriptionsAsync",
                        arguments = new[] { updateAfterFirst }
                    }));
                }
            }
            pending.Write(buffer, start, response.Count - start);
        }
        await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, ct);
        return events;

        ValueTask SendAsync(string frame) => socket.SendAsync(Encoding.UTF8.GetBytes(frame + recordSeparator).AsMemory(), WebSocketMessageType.Text, true, ct);
    }
}
