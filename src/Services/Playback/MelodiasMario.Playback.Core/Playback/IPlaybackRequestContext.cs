using MelodiasMario.Playback.Core.Discovery;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;

namespace MelodiasMario.Playback.Core.Playback;

/// <summary>Discord and SDK operations scoped to a single incoming request.</summary>
public interface IPlaybackRequestContext
{
    IPlaybackFeedback Feedback
    {
        get;
    }
    Task<PlaybackSession?> JoinAsync(CancellationToken cancellationToken);
    Task<int?> SelectAsync(PlaybackSession session, IReadOnlyList<string> tracks, PickerSelections.Selection selection, CancellationToken cancellationToken);
    string? ReadUri(string encoded);
}
