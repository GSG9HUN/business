namespace MelodiasMario.Playback.Core.Playback.Models;

/// <summary>Identity and source captured before asynchronous voice or provider work.</summary>
public sealed record PlaybackRequest(ulong GuildId, ulong UserId, string Username, string? RequestedBy, string Query, string Mode)
{
    public Guid OperationId { get; } = Guid.NewGuid();
    public string Mention => $"<@{UserId}>";
    public string DisplayName => string.IsNullOrWhiteSpace(RequestedBy) || RequestedBy.TrimStart().StartsWith("<@", StringComparison.Ordinal)
        ? Username : RequestedBy.Trim();
}
