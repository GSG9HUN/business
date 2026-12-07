using System.Net.Http.Headers;
using DC_bot.Db;
using MelodiasMario.InternalHttp.Clients;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace API.Services.Identity;

/// <summary>Maintains the temporary legacy FK targets and expiring premium grants from one private snapshot.</summary>
internal sealed class IdentityProjectionWorker : BackgroundService
{
    private readonly IDbContextFactory<BotDbContext> _botDbContextFactory;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly InternalClientSettings _projectionSettings;
    private readonly ILogger<IdentityProjectionWorker> _logger;

    private string _applyProjection = string.Empty;

    public IdentityProjectionWorker(
        IDbContextFactory<BotDbContext> botDbContextFactory,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        InternalClientSettings identitySettings,
        ILogger<IdentityProjectionWorker> logger)
    {
        _botDbContextFactory = botDbContextFactory;
        _httpClientFactory = httpClientFactory;
        _projectionSettings = InternalClientSettings.Read(configuration, "legacy-projection", "identity", "projection");
        if (_projectionSettings.BaseAddress != identitySettings.BaseAddress)
        {
            throw new InvalidOperationException("Projection and mobile calls must target the same Identity owner.");
        }

        _logger = logger;
    }

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        using var script = typeof(IdentityProjectionWorker).Assembly.GetManifestResourceStream("ApplyProjection.sql")
            ?? throw new InvalidOperationException("Missing Identity projection SQL.");
        using var reader = new StreamReader(script);
        _applyProjection = await reader.ReadToEndAsync(cancellationToken);

        // Startup must fail before accepting traffic if the initial projection cannot be installed.
        await RefreshAsync(cancellationToken);
        await base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);

            try
            {
                await RefreshAsync(stoppingToken);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError("Identity projection failed ({FailureType}). Existing premium grants expire automatically.", error.GetType().Name);
            }
        }
    }

    internal async Task RefreshAsync(CancellationToken cancellationToken)
    {
        await using var botDbContext = await _botDbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await botDbContext.Database.BeginTransactionAsync(cancellationToken);
        // Serialize fetch and apply across gateway replicas to prevent an older response overwriting a newer one.
        await botDbContext.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(610621)", cancellationToken);
        using var client = _httpClientFactory.CreateClient("IdentityProjection");
        client.BaseAddress = _projectionSettings.BaseAddress;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _projectionSettings.CreateToken());
        using var response = await client.PostAsync("/internal/v1/identity/projection", null, cancellationToken);
        response.EnsureSuccessStatusCode();
        var snapshot = await response.Content.ReadAsStringAsync(cancellationToken);

        await botDbContext.Database.ExecuteSqlRawAsync(
            _applyProjection,
            new object[] { new NpgsqlParameter("snapshot", snapshot) },
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
