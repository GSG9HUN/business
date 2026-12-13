using DC_bot.Interface.Discord;
using DC_bot.Interface.Service.Music.Playback.Models;
using DC_bot.Service.Music.Lifecycle.Models;
using DSharpPlus;
using DSharpPlus.EventArgs;
using MelodiasMario.Playback.Core.Discovery;

namespace DC_bot.Interface.Service.Music.Discovery;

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
