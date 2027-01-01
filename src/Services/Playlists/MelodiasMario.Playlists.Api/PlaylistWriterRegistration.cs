using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.Playlists.Api.Security;
using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using MelodiasMario.Playlists.Infrastructure;
using MelodiasMario.Playlists.Persistence;

namespace MelodiasMario.Playlists.Api;

/// <summary>Registers playlist storage, admission and catalog operations.</summary>
internal static class PlaylistWriterRegistration
{
    private const string MaxPlaylistsPerGuild = "MaxPlaylistsPerGuild";
    private const string MaxTracksPerPlaylist = "MaxTracksPerPlaylist";
    private const string MaxImportedTracks = "MaxImportedTracks";
    private const string OptionsSection = "PlaylistOptions";
    private const string AdmissionSecondsKey = "PlaylistOwner:AdmissionSeconds";
    private const string ReadinessCheck = "playlist-owner";
    private const string ConnectionName = "Playlists";
    private const int MinimumPlaylistLimit = 1;
    private const int MinimumAdmissionSeconds = 1;
    private const int MaximumAdmissionSeconds = 5;
    private static readonly TimeSpan ReadinessTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan IdentityTimeout = TimeSpan.FromSeconds(3);

    /// <summary>Registers scoped writer dependencies and validates the configured limits.</summary>
    internal static void AddPlaylistWriterHost(this IServiceCollection services, IConfiguration configuration)
    {
        var seconds = configuration.GetValue<int>(AdmissionSecondsKey);

        if (seconds is < MinimumAdmissionSeconds or > MaximumAdmissionSeconds)
        {
            throw new InvalidOperationException(
                $"Set an explicit admission lifetime of {MinimumAdmissionSeconds} to {MaximumAdmissionSeconds} seconds."
            );
        }

        var settings = InternalClientSettings.Read(configuration, InternalServiceNames.Playlists, InternalServiceNames.Identity);
        string[] callers = [InternalServiceNames.Playback, InternalServiceNames.MobilePlayback, InternalServiceNames.MobileGateway];

        foreach (var caller in callers)
        {
            if (string.IsNullOrWhiteSpace(configuration[InternalHttpDefaults.CallerKeyPrefix + caller]))
            {
                throw new InvalidOperationException($"Missing caller credential for {caller}.");
            }
        }

        var limits = new PlaylistTrackLimits(
            ReadLimit(configuration, MaxPlaylistsPerGuild),
            ReadLimit(configuration, MaxTracksPerPlaylist),
            ReadLimit(configuration, MaxImportedTracks)
        );

        services.AddSingleton(settings);
        services.AddHealthChecks()
            .AddCheck<PlaylistReadiness>(ReadinessCheck, tags: [InternalHttpDefaults.ReadinessTag], timeout: ReadinessTimeout);

        services.AddHttpContextAccessor();
        services.AddHttpClient(IdentityPlaylistClient.ClientName, client => client.Timeout = IdentityTimeout)
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false })
            .RedactLoggedHeaders(_ => true);
        services.AddScoped<IdentityPlaylistClient>();
        services.AddScoped<IPlaylistAccessReader>(provider => provider.GetRequiredService<IdentityPlaylistClient>());
        services.AddScoped(provider => new PlaylistAccessService(
            provider.GetRequiredService<IPlaylistAccessReader>(),
            TimeSpan.FromSeconds(seconds)
        ));
        services.AddScoped<IPlaylistAdmission, IdentityPlaylistAdmission>();
        services.AddSingleton(limits);
        services.AddScoped(provider => new PlaylistWriteOrigin(
            OperationHeader.Read(provider.GetRequiredService<IHttpContextAccessor>().HttpContext)
        ));
        services.AddPlaylistWriter(configuration.GetConnectionString(ConnectionName));
        services.AddScoped<PlaylistCatalogService>();
        services.AddScoped<PlaylistTrackWriter>();
        services.AddScoped<CreatePlaylistUseCase>();
        services.AddScoped<GetPlaylistsUseCase>();
        services.AddScoped<RenamePlaylistUseCase>();
        services.AddScoped<DeletePlaylistUseCase>();
        services.AddScoped<SetPlaylistArtworkUseCase>();
        services.AddScoped<RemovePlaylistTrackUseCase>();
        services.AddScoped<CreatePlaylistFromSnapshotUseCase>();
        services.AddScoped<GetPlaylistSnapshotUseCase>();
    }

    /// <summary>Reads a required positive catalog limit before registering the playlist owner.</summary>
    private static int ReadLimit(IConfiguration configuration, string limit)
    {
        var value = configuration.GetValue<int>($"{OptionsSection}:{limit}");

        if (value < MinimumPlaylistLimit)
        {
            throw new InvalidOperationException($"Supply a positive limit for {limit}.");
        }

        return value;
    }
}
