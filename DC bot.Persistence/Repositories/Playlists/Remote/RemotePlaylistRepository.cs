using System.Net;
using MelodiasMario.Playlists.Contracts.Catalog;
using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;

namespace DC_bot.Repositories.Playlists.Remote;

internal sealed class RemotePlaylistRepository(PlaylistTransport transport) : IPlaylistRepository
{
    public async Task<IReadOnlyList<PlaylistSummary>> GetByGuildAsync(ulong guildId, CancellationToken ct)
    {
        return await transport.RequiredAsync<PlaylistSummary[]>(guildId, HttpMethod.Get, "", null, ct);
    }

    public Task<PlaylistMetadata?> GetByIdAsync(long id, CancellationToken ct)
    {
        return transport.SendAsync<PlaylistMetadata>(null, HttpMethod.Get, $"/internal/v1/playlists/{id}/metadata", null, ct, HttpStatusCode.NotFound);
    }

    public Task<PlaylistMetadata?> GetByGuildAndNameAsync(ulong guildId, string name, CancellationToken ct)
    {
        return transport.SendAsync<PlaylistMetadata>(guildId, HttpMethod.Get, "/metadata?name=" + Uri.EscapeDataString(name),
            null, ct, HttpStatusCode.NotFound);
    }

    public async Task<bool> ExistsAsync(ulong guildId, string name, CancellationToken ct)
    {
        return await GetByGuildAndNameAsync(guildId, name, ct) is not null;
    }

    public Task<IReadOnlyList<PlaylistTrack>> GetTracksAsync(long id, CancellationToken ct)
    {
        return GetTracksForPlaylistsAsync([id], ct);
    }

    public async Task<IReadOnlyList<PlaylistTrack>> GetTracksForPlaylistsAsync(IReadOnlyCollection<long> ids, CancellationToken ct)
    {
        var guild = PlaylistDelegation.Current.GuildId ?? throw new InvalidOperationException("Authorize the guild before reading tracks.");
        return await transport.RequiredAsync<PlaylistTrack[]>(guild, HttpMethod.Post, "/tracks/query", ids, ct);
    }

    public async Task<PlaylistCreationResult> CreateEmptyAsync(ulong guildId, string name, CancellationToken ct)
    {
        var reply = await transport.RequiredAsync<PlaylistWriteReply>(guildId, HttpMethod.Post, "", new CreatePlaylistRequest(name), ct);
        return new PlaylistCreationResult(Enum.Parse<PlaylistCreationStatus>(reply.Status), name, reply.PlaylistId);
    }

    public async Task<PlaylistMutationStatus> RenameAsync(PlaylistMutationTarget target, string name, CancellationToken ct)
    {
        var reply = await transport.RequiredAsync<PlaylistWriteReply>(target.GuildId, HttpMethod.Put, $"/{target.PlaylistId}/name",
            new RenamePlaylistRequest(name, target.ExpectedName), ct);
        return Enum.Parse<PlaylistMutationStatus>(reply.Status);
    }

    public async Task<bool> SetArtworkAsync(PlaylistMutationTarget target, string? uri, CancellationToken ct)
    {
        var reply = await transport.RequiredAsync<PlaylistWriteReply>(target.GuildId, HttpMethod.Put, $"/{target.PlaylistId}/artwork",
            new ArtworkRequest(uri, target.ExpectedName), ct);
        return reply.Status == nameof(PlaylistMutationStatus.Updated);
    }

    public async Task<bool> DeleteAsync(PlaylistMutationTarget target, CancellationToken ct)
    {
        var reply = await transport.RequiredAsync<PlaylistWriteReply>(target.GuildId, HttpMethod.Delete,
            $"/{target.PlaylistId}" + PlaylistQuery.Build(target.ExpectedName), null, ct);
        return reply.Status == nameof(PlaylistMutationStatus.Updated);
    }
}
