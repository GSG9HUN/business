using System.Globalization;
using MelodiasMario.Identity.Core.Users;
using MelodiasMario.Playback.Core.Queue.Models;

namespace API.Services.Playback;

/// <summary>Resolves requester mentions once per snapshot, without storing a cross-guild profile cache.</summary>
public sealed class RequesterDisplayNameResolver(IRequesterNameReader requesterNames)
{
    public async Task<string?> ResolveAsync(string? requestedBy, string? displayName, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var plain = RequesterName.Plain(displayName) ?? RequesterName.Plain(requestedBy);
        if (plain is not null || MentionId(requestedBy) is not { } id)
        {
            return plain;
        }

        var names = await requesterNames.GetNamesAsync([id], cancellationToken);
        return RequesterName.Plain(names.GetValueOrDefault(id));
    }

    public async Task<(IReadOnlyList<QueueItemRecord> Waiting, IReadOnlyList<QueueItemRecord> Display)> ResolveQueueAsync(
        IReadOnlyList<QueueItemRecord> waiting, IReadOnlyList<QueueItemRecord> display, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var ids = waiting.Concat(display)
            .Where(item => RequesterName.Plain(item.RequestedByDisplayName) is null)
            .Select(item => MentionId(item.RequestedBy))
            .OfType<ulong>()
            .Distinct();
        var names = new Dictionary<ulong, string>();
        foreach (var batch in ids.Chunk(IRequesterNameReader.BatchSize))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var resolved = await requesterNames.GetNamesAsync(batch, cancellationToken);
            foreach (var id in batch)
            {
                if (RequesterName.Plain(resolved.GetValueOrDefault(id)) is { } name)
                {
                    names[id] = name;
                }
            }
        }

        QueueItemRecord Resolve(QueueItemRecord item)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var name = RequesterName.Plain(item.RequestedByDisplayName) ?? RequesterName.Plain(item.RequestedBy)
                ?? names.GetValueOrDefault(MentionId(item.RequestedBy) ?? 0);
            return item with { RequestedBy = name };
        }

        return (waiting.Select(Resolve).ToArray(), display.Select(Resolve).ToArray());
    }

    private static ulong? MentionId(string? requestedBy)
    {
        var mention = requestedBy?.Trim();
        if (mention is null || !mention.StartsWith("<@", StringComparison.Ordinal) || !mention.EndsWith('>'))
        {
            return null;
        }

        var identifier = mention[2..^1];
        if (identifier.StartsWith('!'))
        {
            identifier = identifier[1..];
        }

        return ulong.TryParse(identifier, NumberStyles.None, CultureInfo.InvariantCulture, out var userId)
            && userId != 0 ? userId : null;
    }
}
