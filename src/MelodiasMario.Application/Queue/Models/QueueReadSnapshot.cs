using MelodiasMario.Interface.Service.Persistence.Models.Queue;

namespace MelodiasMario.Application.Queue.Models;

/// <summary>Carries the existing sequential waiting-queue and display-history reads.</summary>
/// <param name="QueuedItems">The waiting occurrences.</param>
/// <param name="DisplayItems">The active-batch display occurrences.</param>
public sealed record QueueReadSnapshot(
    IReadOnlyList<QueueItemRecord> QueuedItems,
    IReadOnlyList<QueueItemRecord> DisplayItems
);
