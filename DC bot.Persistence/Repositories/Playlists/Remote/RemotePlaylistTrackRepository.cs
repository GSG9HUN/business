using System.Net;
using MelodiasMario.Playlists.Contracts.Catalog;
using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;

namespace DC_bot.Repositories.Playlists.Remote;

internal sealed class RemotePlaylistTrackRepository(PlaylistTransport transport) : IPlaylistTrackRepository
{
    public Task<TrackChange?> CheckAppendAsync(PlaylistMutationTarget target, string? commandId, CancellationToken ct)
    {
        return CheckAsync(target.GuildId, $"/{target.PlaylistId}/append-check" + PlaylistQuery.Build(target.ExpectedName, commandId), ct);
    }

    public Task<TrackChange?> CheckImportAsync(ulong guildId, string name, string? commandId, CancellationToken ct)
    {
        return CheckAsync(guildId, "/import-check" + PlaylistQuery.Build(null, commandId, name), ct);
    }

    private async Task<TrackChange?> CheckAsync(ulong guild, string path, CancellationToken ct)
    {
        var reply = await transport.SendAsync<PlaylistWriteReply>(guild, HttpMethod.Get, path, null, ct, HttpStatusCode.NoContent);
        return reply is null ? null : Map(reply);
    }

    public async Task<TrackChange> AppendAsync(PlaylistMutationTarget target, PlaylistTrackInput track, string? commandId, CancellationToken ct)
    {
        var body = new AppendRequest(commandId, target.ExpectedName, Encode(track));
        return Map(await transport.RequiredAsync<PlaylistWriteReply>(target.GuildId, HttpMethod.Post, $"/{target.PlaylistId}/tracks", body, ct));
    }

    public async Task<TrackChange> ImportAsync(ulong guildId, string name, IReadOnlyList<PlaylistTrackInput> tracks, string? commandId, CancellationToken ct)
    {
        var body = new ImportRequest(commandId, name, tracks.Select(Encode).ToArray());
        return Map(await transport.RequiredAsync<PlaylistWriteReply>(guildId, HttpMethod.Post, "/import", body, ct));
    }

    public async Task<TrackChangeStatus> RemoveAsync(PlaylistMutationTarget target, int position, CancellationToken ct)
    {
        var path = $"/{target.PlaylistId}/tracks/{position}" + PlaylistQuery.Build(target.ExpectedName);
        return Map(await transport.RequiredAsync<PlaylistWriteReply>(target.GuildId, HttpMethod.Delete, path, null, ct)).Status;
    }

    private static EncodedTrack Encode(PlaylistTrackInput track) => new(track.Source, track.TrackIdentifier, track.TrackUri);

    private static TrackChange Map(PlaylistWriteReply reply) => new(Enum.Parse<TrackChangeStatus>(reply.Status), reply.SavedCount);
}
