using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Features.AudioEffects.Presentation;
using MelodiasMario.Playback.Host.Discord.Features.Discovery.Presentation;
using MelodiasMario.Playback.Host.Discord.Features.Guilds.Presentation;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Discord.Features.Playlists.Presentation;
using MelodiasMario.Playback.Host.Discord.Features.Queue.Presentation;
using MelodiasMario.Playback.Host.Discord.Features.Utility.Presentation;

namespace MelodiasMario.Playback.Host.Discord.Common.Presentation;

/// <summary>Composes feature title mappings once. Lookup names are case insensitive, translation keys are exact.</summary>
internal static class ResponseTitles
{
    private static readonly Dictionary<string, (string Default, string? Success, string? Information)> Commands =
        new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, string> Outcomes = new(StringComparer.Ordinal);

    static ResponseTitles()
    {
        AudioEffectsPresenter.RegisterTitles();
        DiscoveryPresenter.RegisterTitles();
        GuildsPresenter.RegisterTitles();
        PlaybackPresenter.RegisterTitles();
        PlaylistsPresenter.RegisterTitles();
        QueuePresenter.RegisterTitles();
        UtilityPresenter.RegisterTitles();
    }

    internal static void Command(string name, string title, string? success = null, string? information = null) =>
        Commands.Add(name, (title, success, information));

    internal static void Outcome(string key, string title) => Outcomes.Add(key, title);

    internal static string ForOutcome(string key, string fallback) => Outcomes.GetValueOrDefault(key, fallback);

    internal static string ForCommand(string name, string fallback)
    {
        if (!Commands.TryGetValue(name, out var titles))
        {
            return fallback;
        }

        return fallback switch
        {
            LocalizationKeys.ResponseSuccessTitle => titles.Success ?? titles.Default,
            LocalizationKeys.ResponseUsageTitle => titles.Information ?? titles.Default,
            _ => titles.Default
        };
    }
}
