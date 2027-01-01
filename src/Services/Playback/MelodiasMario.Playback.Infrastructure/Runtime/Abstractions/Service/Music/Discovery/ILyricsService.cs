using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;

namespace MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Discovery;

/// <summary>Provides localized lyrics lookup through the existing playback result contract.</summary>
public interface ILyricsService
{

    /// <summary>Executes a validated command argument for the requesting Discord user.</summary>
    Task<PlaybackControlResult> ExecuteAsync(
        IDiscordMessage message,
        string arguments,
        CancellationToken cancellationToken = default);
}
