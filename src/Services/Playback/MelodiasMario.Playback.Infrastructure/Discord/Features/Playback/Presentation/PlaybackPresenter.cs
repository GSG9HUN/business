using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;

namespace MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;

internal static class PlaybackPresenter
{
    internal static void RegisterTitles()
    {
        ResponseTitles.Command(CommandNames.NowPlaying, LocalizationKeys.ResponseNowPlayingTitle);
        ResponseTitles.Command(CommandNames.Skip, LocalizationKeys.ResponseSkipTitle, LocalizationKeys.ResponseSkipSuccessTitle, LocalizationKeys.ResponseSkipInfoTitle);
        ResponseTitles.Command(CommandNames.Seek, LocalizationKeys.ResponseSeekTitle, LocalizationKeys.ResponseSeekSuccessTitle, LocalizationKeys.ResponseSeekInfoTitle);
        ResponseTitles.Command(CommandNames.Forward, LocalizationKeys.ResponseSeekTitle, LocalizationKeys.ResponseForwardSuccessTitle, LocalizationKeys.ResponseForwardInfoTitle);
        ResponseTitles.Command(CommandNames.Rewind, LocalizationKeys.ResponseSeekTitle, LocalizationKeys.ResponseRewindSuccessTitle, LocalizationKeys.ResponseRewindInfoTitle);
        ResponseTitles.Command(CommandNames.Restart, LocalizationKeys.ResponseSeekTitle, LocalizationKeys.ResponseRestartSuccessTitle, LocalizationKeys.ResponseRestartInfoTitle);
        ResponseTitles.Outcome(LocalizationKeys.RepeatCommandRepeatingOn, LocalizationKeys.ResponseOutcomeRepeatCommandRepeatingOnTitle);
        ResponseTitles.Outcome(LocalizationKeys.RepeatCommandRepeatingOff, LocalizationKeys.ResponseOutcomeRepeatCommandRepeatingOffTitle);
        ResponseTitles.Outcome(LocalizationKeys.RepeatListCommandRepeatingOn, LocalizationKeys.ResponseOutcomeRepeatListCommandRepeatingOnTitle);
        ResponseTitles.Outcome(LocalizationKeys.RepeatListCommandRepeatingOff, LocalizationKeys.ResponseOutcomeRepeatListCommandRepeatingOffTitle);
        ResponseTitles.Outcome(LocalizationKeys.PreviousCommandError, LocalizationKeys.ResponseOutcomePreviousCommandErrorTitle);
        ResponseTitles.Outcome(LocalizationKeys.ResumeCommandError, LocalizationKeys.ResponseOutcomeResumeCommandErrorTitle);
        ResponseTitles.Outcome(LocalizationKeys.SeekCommandInvalid, LocalizationKeys.ResponseOutcomeSeekCommandInvalidTitle);
        ResponseTitles.Outcome(LocalizationKeys.SeekCommandOutsideTrack, LocalizationKeys.ResponseInvalidPositionTitle);
        ResponseTitles.Outcome(LocalizationKeys.SeekCommandUnsupported, LocalizationKeys.ResponseSeekUnsupportedTitle);
        ResponseTitles.Outcome(ValidationErrorKeys.UserNotInVoiceChannel, LocalizationKeys.ResponseVoiceRequiredTitle);
        ResponseTitles.Outcome(ValidationErrorKeys.BotIsNotConnectedError, LocalizationKeys.ResponsePlaybackUnavailableTitle);
        ResponseTitles.Outcome(ValidationErrorKeys.LavalinkError, LocalizationKeys.ResponsePlaybackUnavailableTitle);
        ResponseTitles.Outcome(ValidationErrorKeys.PlaybackOutcomeUnknown, LocalizationKeys.ResponsePlaybackPendingTitle);
        ResponseTitles.Outcome(ValidationErrorKeys.PlaybackStatePending, LocalizationKeys.ResponsePlaybackPendingTitle);
        ResponseTitles.Outcome(ValidationErrorKeys.PlaybackBusy, LocalizationKeys.ResponsePlaybackPendingTitle);
        ResponseTitles.Outcome(LocalizationKeys.PlaybackWrongVoiceChannel, LocalizationKeys.ResponseSameVoiceTitle);
        ResponseTitles.Outcome(LocalizationKeys.NowPlayingCommandNoTrack, LocalizationKeys.ResponseNoTrackTitle);
        ResponseTitles.Outcome(LocalizationKeys.SkipCommandError, LocalizationKeys.ResponseNoTrackTitle);
        ResponseTitles.Outcome(LocalizationKeys.PauseCommandError, LocalizationKeys.ResponseNoTrackTitle);
        ResponseTitles.Outcome(LocalizationKeys.MusicEmptyLeave, LocalizationKeys.ResponsePlaybackClearedTitle);
        ResponseTitles.Outcome(LocalizationKeys.PauseCommandResponse, LocalizationKeys.ResponsePauseTitle);
        ResponseTitles.Outcome(LocalizationKeys.ResumeCommandResponse, LocalizationKeys.ResponseResumeTitle);
        ResponseTitles.Outcome(LocalizationKeys.PreviousCommandResponse, LocalizationKeys.ResponsePreviousTitle);
    }
}
