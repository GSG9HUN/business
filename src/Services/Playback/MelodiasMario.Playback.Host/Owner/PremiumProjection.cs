using System.Net.Http.Headers;
using MelodiasMario.InternalHttp.Clients;
using Npgsql;
using NpgsqlTypes;

namespace MelodiasMario.Playback.Host.Owner;

/// <summary>Fetch before writing. Expired grants cannot authorize a larger queue or repeat snapshot.</summary>
internal sealed class PremiumProjection(string connection, IConfiguration configuration, ILogger logger) : IDisposable
{
    private readonly InternalClientSettings _identity = InternalClientSettings.Read(configuration, "playback", "identity");
    private readonly HttpClient _client = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
    {
        Timeout = TimeSpan.FromSeconds(8),
        MaxResponseContentBufferSize = 8 * 1024 * 1024
    };

    internal async Task RefreshAsync(CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get,
            new Uri(_identity.BaseAddress, "/internal/v1/identity/playback/entitlements"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _identity.CreateToken());
        using var response = await _client.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadAsStringAsync(ct);
        await using var db = new NpgsqlConnection(connection);
        await db.OpenAsync(ct);
        await using var apply = new NpgsqlCommand("SELECT apply_playback_grants($1)", db);
        apply.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Jsonb, Value = payload });
        await apply.ExecuteNonQueryAsync(ct);
    }

    internal async Task RunAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
        while (await timer.WaitForNextTickAsync(ct))
        {
            try
            {
                await RefreshAsync(ct);
            }
            catch (Exception error) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning("Premium refresh failed ({Failure}). Previous grants expire within one minute.", error.GetType().Name);
            }
        }
    }

    public void Dispose() => _client.Dispose();
}
