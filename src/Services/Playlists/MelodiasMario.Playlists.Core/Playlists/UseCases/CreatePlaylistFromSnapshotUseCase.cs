using System.Security.Cryptography;
using System.Text.Json;
using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists.UseCases;

/// <summary>Fingerprints the normalized name and the exact ordered occurrence payload.</summary>
public sealed class CreatePlaylistFromSnapshotUseCase(IPlaylistSnapshotRepository playlistSnapshotRepository)
{
    public Task<SnapshotResult> ExecuteAsync(PlaylistSnapshot snapshot, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!PlaylistName.TryNormalize(snapshot.Name, out var name))
        {
            return Task.FromResult(new SnapshotResult(null, "InvalidPlaylistName"));
        }

        if (snapshot.GuildId == 0 || snapshot.UserId == 0 || string.IsNullOrWhiteSpace(snapshot.RequestId)
            || snapshot.RequestId.Length > 128 || snapshot.RequestId.Any(char.IsControl)
            || snapshot.Tracks.IsDefaultOrEmpty
            || snapshot.Tracks.Any(track => track is null || track.OccurrenceId <= 0
                || string.IsNullOrWhiteSpace(track.Identifier) || track.Identifier.Length > 1024
                || !Uri.TryCreate(track.Url, UriKind.Absolute, out var uri) || track.Url.Length > 1024
                || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
                || string.IsNullOrWhiteSpace(uri.Host) || uri.UserInfo.Length != 0)
            || snapshot.Tracks.DistinctBy(track => track.OccurrenceId).Count() != snapshot.Tracks.Length)
        {
            return Task.FromResult(new SnapshotResult(null, "InvalidQueueSnapshot"));
        }

        var normalized = snapshot with
        {
            Name = name
        };
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new
        {
            Version = 1,
            normalized.Name,
            normalized.Tracks
        });
        var fingerprint = Convert.ToHexString(SHA256.HashData(bytes));

        return playlistSnapshotRepository.CreateAsync(normalized, fingerprint, cancellationToken);
    }
}
