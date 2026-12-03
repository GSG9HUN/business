using Lavalink4NET;
using Lavalink4NET.Rest.Entities.Tracks;
using Lavalink4NET.Tracks;
using MelodiasMario.Application.Playlists.Models;
using MelodiasMario.Application.Playlists.Ports;
using MelodiasMario.Interface.Service.Persistence.Models.Playlists;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Service.Music.PlaylistService;


/// <summary>Adapts Lavalink source resolution and encoded metadata to the playlist provider port.</summary>
/// <param name="audioService">The existing process-owned audio service.</param>
/// <param name="resolveSearchMode">The canonical search resolver supplied by host composition.</param>
/// <param name="logger">The playlist operation logger.</param>
public sealed class PlaylistTrackLoader(
    IAudioService audioService,
    Func<string, TrackSearchMode> resolveSearchMode,
    ILogger logger
) : IPlaylistTrackProvider
{
    private const int SourceLoadFailureEventId = 2013;
    private const string SourceLoadFailureEventName = "LavalinkOperationFailed";


    /// <inheritdoc />
    public async Task<PlaylistTrackLoadResult> LoadTracksAsync(
        string reference,
        string operationName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var searchMode = resolveSearchMode(reference);

        try
        {
            var loaded = await audioService.Tracks.LoadTracksAsync(
                reference,
                searchMode,
                cancellationToken: cancellationToken
            )
                .ConfigureAwait(false);
            var tracks = loaded.Tracks.ToList();

            if (tracks.Count == 0 && loaded.Track is not null)
            {
                tracks.Add(loaded.Track);
            }

            var records = tracks.Select(track => new PlaylistTrackCreateRecord(
                searchMode.ToString(),
                track.ToString(),
                track.Uri?.ToString() ?? string.Empty
            ))
                .ToList();

            return new PlaylistTrackLoadResult(loaded.IsFailed, records);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(
                new EventId(SourceLoadFailureEventId, SourceLoadFailureEventName),
                exception,
                "Lavalink operation failed: {Operation}",
                operationName
            );
            throw;
        }
    }

    /// <inheritdoc />
    public PlaylistTrackMetadata ReadMetadata(string identifier)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identifier);
        var track = LavalinkTrack.Parse(identifier, null);

        return new PlaylistTrackMetadata(track.Title, track.Author, track.Duration);
    }
}
