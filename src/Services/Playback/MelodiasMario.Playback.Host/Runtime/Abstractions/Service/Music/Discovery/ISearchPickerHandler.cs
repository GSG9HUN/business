using DSharpPlus;
using DSharpPlus.EventArgs;
using MelodiasMario.Playback.Core.Discovery;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Models;

namespace MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Discovery;

/// <summary>Owns expiring personal Discord search choices and their opt-in preference.</summary>
public interface ISearchPickerHandler
{

    /// <summary>Reads or changes the requesting user's persistent picker preference.</summary>
    Task<PlaybackControlResult> ConfigureAsync(IDiscordMessage message, string arguments, CancellationToken token = default);

    /// <summary>Awaits a user-owned choice among at most five search results.</summary>
    Task<int?> SelectAsync(
        IDiscordMessage message,
        PlaybackSession session,
        IReadOnlyList<string> encodedTracks,
        PickerSelections.Selection selection,
        CancellationToken token = default);

    /// <summary>Validates and acknowledges a picker interaction without trusting its custom identifier as authorization.</summary>
    Task OnComponentInteractionAsync(DiscordClient client, ComponentInteractionCreatedEventArgs args);
}
