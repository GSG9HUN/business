using DSharpPlus.Entities;
using MelodiasMario.Configuration;
using MelodiasMario.Constants;
using MelodiasMario.Helper;
using MelodiasMario.Interface.Service.Localization;
using MelodiasMario.Presentation.Results;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Presentation.Embeds;

/// <summary>Owns localized severity classification, palette normalization and Discord embed text limits.</summary>
/// <param name="localization">Resolves labels and text in the guild language.</param>
/// <param name="botSettings">Supplies the configured usage prefix.</param>
public sealed class DiscordEmbedFactory(ILocalizationService localization, IOptions<BotSettings>? botSettings = null)
{
    /// <summary>The approved success accent.</summary>
    public static readonly DiscordColor SuccessColor = new(0x38db59);

    /// <summary>The approved warning accent.</summary>
    public static readonly DiscordColor WarningColor = new(0xf6c728);

    /// <summary>The approved error accent.</summary>
    public static readonly DiscordColor ErrorColor = new(0xed4245);

    /// <summary>The approved information accent.</summary>
    public static readonly DiscordColor InfoColor = new(0x3498db);

    private const string DefaultCommandPrefix = "!";
    private const int MaxEmbedTitleLength = 256;
    private const int MaxEmbedDescriptionLength = 4096;
    private const int MaxEmbedFooterLength = 2048;
    private const int MaxEmbedTotalLength = 6000;

    /// <summary>Classifies user conditions as warnings and other validation failures as errors.</summary>
    public DiscordEmbed CreateValidationEmbed(ulong? guildId, string errorKey)
    {
        var userCondition = errorKey is ValidationErrorKeys.UserNotInVoiceChannel
            or ValidationErrorKeys.BotIsNotConnectedError
            or ValidationErrorKeys.QueueCapacityExceeded
            or ValidationErrorKeys.PlaybackStatePending
            or ValidationErrorKeys.PlaybackOutcomeUnknown
            or ValidationErrorKeys.PlaybackSuperseded
            or ValidationErrorKeys.PlaybackBusy
            or LocalizationKeys.PlaybackWrongVoiceChannel
            or LocalizationKeys.NowPlayingCommandNoTrack
            or LocalizationKeys.PauseCommandError
            or LocalizationKeys.ResumeCommandError
            or LocalizationKeys.SkipCommandError
            or LocalizationKeys.PreviousCommandError
            or LocalizationKeys.VolumeCommandInvalid
            or LocalizationKeys.SeekCommandInvalid
            or LocalizationKeys.SeekCommandUnsupported
            or LocalizationKeys.PlaybackAudioUnsupported
            or LocalizationKeys.PlaybackAudioOutcomeUnknown
            or LocalizationKeys.FiltersCommandInvalid
            or LocalizationKeys.BassBoostCommandInvalid
            or LocalizationKeys.FiltersParameterInvalid
            or LocalizationKeys.FiltersCommandUnsupported
            or LocalizationKeys.FiltersCommandOutcomeUnknown
            or LocalizationKeys.QueueCommandInvalid
            or LocalizationKeys.QueueCommandChanged
            or LocalizationKeys.DiscoveryInvalid
            or LocalizationKeys.DiscoveryNoTrack
            or LocalizationKeys.LyricsUnavailable
            or LocalizationKeys.RecommendationsUnavailable
            or LocalizationKeys.FavoriteEmpty
            or LocalizationKeys.FavoriteMissing
            or LocalizationKeys.FiltersAdvancedInvalid
            or LocalizationKeys.FilterPresetInvalid
            or LocalizationKeys.FilterPresetForbidden
            or LocalizationKeys.FilterPresetMissing
            or LocalizationKeys.FilterPresetExists
            or LocalizationKeys.FilterPresetUnsupported
            or LocalizationKeys.MusicVoteRequired
            or LocalizationKeys.MusicConfigForbidden
            or LocalizationKeys.LanguageCommandInvalidLanguage
            or LocalizationKeys.SlashCommandGuildOnly;
        return CreateEmbed(
            guildId,
            GetForGuild(guildId, errorKey),
            userCondition ? DiscordColor.Gold : DiscordColor.Red,
            DiscordResponseTitleResolver.GetStatusTitleKey(
                errorKey,
                userCondition ? LocalizationKeys.ResponseWarningTitle : LocalizationKeys.ResponseErrorTitle
            )
        );
    }

    /// <summary>Builds a localized embed with the approved palette and bounded text fields.</summary>
    public DiscordEmbed CreateEmbed(
        ulong? guildId,
        string description,
        DiscordColor? color = null,
        string? titleKey = null,
        string? footerKey = null
    )
    {
        var requestedColor = color ?? DiscordColor.Azure;
        var selectedColor = requestedColor.Value == DiscordColor.Green.Value ? SuccessColor
            : requestedColor.Value == DiscordColor.Gold.Value ? WarningColor
            : requestedColor.Value == DiscordColor.Red.Value ? ErrorColor
            : requestedColor.Value == DiscordColor.Azure.Value ? InfoColor : requestedColor;
        var labelKey = selectedColor.Value == SuccessColor.Value ? LocalizationKeys.ResponseSuccessLabel
            : selectedColor.Value == WarningColor.Value ? LocalizationKeys.ResponseWarningLabel
            : selectedColor.Value == ErrorColor.Value ? LocalizationKeys.ResponseErrorLabel : LocalizationKeys.ResponseInfoLabel;
        var label = GetForGuild(guildId, labelKey);
        var title = DiscordTextSanitizer.Truncate(
            GetForGuild(guildId, titleKey ?? LocalizationKeys.ResponseUsageTitle),
            MaxEmbedTitleLength
        );
        var body = DiscordTextSanitizer.Truncate(description, MaxEmbedDescriptionLength);
        var footerLimit = Math.Min(MaxEmbedFooterLength, MaxEmbedTotalLength - title.Length - body.Length - label.Length);
        var footer = footerKey is null ? null : DiscordTextSanitizer.Truncate(
            GetForGuild(guildId, footerKey, botSettings?.Value.Prefix ?? DefaultCommandPrefix),
            footerLimit
        );
        return new DiscordEmbedBuilder
        {
            Title = title,
            Description = body,
            Color = selectedColor,
            Footer = footer is null ? null : new DiscordEmbedBuilder.EmbedFooter { Text = footer }
        }.WithAuthor(label)
            .Build();
    }

    /// <summary>Resolves presentation labels using the selected guild or default language.</summary>
    private string GetForGuild(ulong? guildId, string key, params object[] args)
    {
        return guildId.HasValue ? localization.Get(guildId.Value, key, args) : localization.Get(key, args);
    }
}
