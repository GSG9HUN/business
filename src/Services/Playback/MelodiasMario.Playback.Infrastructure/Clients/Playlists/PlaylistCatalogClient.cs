using System.Net;
using MelodiasMario.Playlists.Contracts.Catalog;
using MelodiasMario.Playlists.Contracts.ReadModels;

namespace MelodiasMario.Playback.Infrastructure.Clients.Playlists;

internal sealed class PlaylistCatalogClient(PlaylistTransport transport)
{
    internal async Task<PlaylistSummary[]> ListAsync(ulong guildId, CancellationToken ct)
    {
        var items = await transport.RequiredAsync<PlaylistSummary[]>(guildId, HttpMethod.Get, "", null, ct);
        return items.All(x => x.GuildId == guildId) ? items : throw new InvalidDataException("Foreign playlist.");
    }

    internal async Task<PlaylistMetadata?> FindAsync(ulong guildId, string name, CancellationToken ct)
    {
        var metadata = await transport.SendAsync<PlaylistMetadata>(guildId, HttpMethod.Get,
            "/metadata?name=" + Uri.EscapeDataString(name), null, ct, HttpStatusCode.NotFound);
        if (metadata is not null && (metadata.GuildId != guildId || metadata.Id <= 0 || metadata.Name != name))
        {
            throw new InvalidDataException("Inconsistent playlist metadata.");
        }
        return metadata;
    }

    internal async Task<PlaylistTrack[]> TracksAsync(PlaylistMetadata target, CancellationToken ct)
    {
        var tracks = await transport.RequiredAsync<PlaylistTrack[]>(target.GuildId, HttpMethod.Post,
            "/tracks/query", new[] { target.Id }, ct);
        return tracks.All(row => row.PlaylistId == target.Id) ? tracks.OrderBy(row => row.OrderNumber).ToArray()
            : throw new InvalidDataException("Foreign playlist track.");
    }

    internal Task<PlaylistWriteReply> CreateAsync(ulong guildId, string name, CancellationToken ct) =>
        transport.RequiredAsync<PlaylistWriteReply>(guildId, HttpMethod.Post, "", new CreatePlaylistRequest(name), ct);

    internal Task<string> DeleteAsync(ulong guildId, string name, CancellationToken ct) =>
        MutateAsync(guildId, name, target => transport.RequiredAsync<PlaylistWriteReply>(guildId, HttpMethod.Delete,
            $"/{target.Id}" + PlaylistQuery.Build(target.Name), null, ct), ct);

    internal Task<string> RenameAsync(ulong guildId, string name, string newName, CancellationToken ct) =>
        !PlaylistName.TryNormalize(newName, out var normalized) ? Task.FromResult("InvalidName")
            : MutateAsync(guildId, name, target => transport.RequiredAsync<PlaylistWriteReply>(guildId, HttpMethod.Put,
                $"/{target.Id}/name", new RenamePlaylistRequest(normalized, target.Name), ct), ct);

    internal Task<string> RemoveAsync(ulong guildId, string name, int position, CancellationToken ct) =>
        position <= 0 ? Task.FromResult("InvalidTrackNumber")
            : MutateAsync(guildId, name, target => transport.RequiredAsync<PlaylistWriteReply>(guildId, HttpMethod.Delete,
                $"/{target.Id}/tracks/{position}" + PlaylistQuery.Build(target.Name), null, ct), ct,
                "InvalidPlaylistName", "PlaylistDoesNotExist");

    private async Task<string> MutateAsync(ulong guildId, string name, Func<PlaylistMetadata, Task<PlaylistWriteReply>> send,
        CancellationToken ct, string invalid = "InvalidName", string missing = "NotFound")
    {
        if (!PlaylistName.TryNormalize(name, out var normalized))
        {
            return invalid;
        }
        var target = await FindAsync(guildId, normalized, ct);
        return target is null ? missing : (await send(target)).Status;
    }

    internal Task<PlaylistWriteReply?> CheckAppendAsync(ulong guildId, long id, string? name, string? commandId, CancellationToken ct) =>
        transport.SendAsync<PlaylistWriteReply>(guildId, HttpMethod.Get, $"/{id}/append-check" + PlaylistQuery.Build(name, commandId),
            null, ct, HttpStatusCode.NoContent);

    internal Task<PlaylistWriteReply?> CheckImportAsync(ulong guildId, string name, string? commandId, CancellationToken ct) =>
        transport.SendAsync<PlaylistWriteReply>(guildId, HttpMethod.Get, "/import-check" + PlaylistQuery.Build(null, commandId, name),
            null, ct, HttpStatusCode.NoContent);

    internal Task<PlaylistWriteReply> AppendAsync(ulong guildId, long id, AppendRequest request, CancellationToken ct) =>
        transport.RequiredAsync<PlaylistWriteReply>(guildId, HttpMethod.Post, $"/{id}/tracks", request, ct);

    internal Task<PlaylistWriteReply> ImportAsync(ulong guildId, ImportRequest request, CancellationToken ct) =>
        transport.RequiredAsync<PlaylistWriteReply>(guildId, HttpMethod.Post, "/import", request, ct);
}
