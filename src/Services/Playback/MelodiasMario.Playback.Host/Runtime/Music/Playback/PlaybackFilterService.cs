using DSharpPlus.Entities;
using Lavalink4NET.Players;
using MelodiasMario.Playback.Contracts.BotCommands.Payloads;
using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Core.AudioEffects.UseCases;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Playback;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;

namespace MelodiasMario.Playback.Host.Runtime.Music.Playback;

/// <summary>Adapts Discord and mobile input to the shared playback runtime.</summary>
public sealed class PlaybackFilterService(
    GuildPlaybackSessions sessions,
    FiltersUseCase filtersUseCase,
    SetBassBoostUseCase setBassBoostUseCase,
    SetSpeedUseCase setSpeedUseCase,
    SetPitchUseCase setPitchUseCase,
    RestoreAudioEffectsUseCase restoreAudioEffectsUseCase,
    PlaybackFilterPresenter presenter) : IPlaybackFilterService
{
    /// <inheritdoc />
    public Task<PlaybackControlResult> FiltersAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string? arguments,
        CancellationToken cancellationToken = default) =>
        presenter.PresentAsync(message.Channel.Guild.Id,
            filtersUseCase.ExecuteAsync(Target(message, member), [arguments ?? "show"], false,
                token => ResolveAccessAsync(message, token), cancellationToken), cancellationToken);

    /// <inheritdoc />
    public Task<PlaybackControlResult> ApplyMobileAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string[] commands,
        CancellationToken cancellationToken = default)
    {
        var result = new AudioEffectsCommandPayload(commands).IsWellFormed()
            ? filtersUseCase.ExecuteAsync(Target(message, member), commands, true,
                token => ResolveAccessAsync(message, token), cancellationToken)
            : Task.FromResult(new AudioEffectsResult(AudioEffectsStatus.InvalidParameter));
        return presenter.PresentAsync(message.Channel.Guild.Id, result, cancellationToken);
    }

    /// <inheritdoc />
    public Task<PlaybackControlResult> BassBoostAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string? level,
        CancellationToken cancellationToken = default) =>
        presenter.PresentAsync(message.Channel.Guild.Id,
            setBassBoostUseCase.ExecuteAsync(Target(message, member), level, cancellationToken), cancellationToken);

    /// <inheritdoc />
    public Task<PlaybackControlResult> SpeedAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string? multiplier,
        CancellationToken cancellationToken = default) =>
        presenter.PresentAsync(message.Channel.Guild.Id,
            setSpeedUseCase.ExecuteAsync(Target(message, member), multiplier, cancellationToken), cancellationToken);

    /// <inheritdoc />
    public Task<PlaybackControlResult> PitchAsync(
        IDiscordMessage message,
        IDiscordMember? member,
        string? multiplier,
        CancellationToken cancellationToken = default) =>
        presenter.PresentAsync(message.Channel.Guild.Id,
            setPitchUseCase.ExecuteAsync(Target(message, member), multiplier, cancellationToken), cancellationToken);

    /// <inheritdoc />
    public Task RestoreAsync(ILavalinkPlayer player, CancellationToken cancellationToken = default)
    {
        var handle = sessions.Players.Find(player.GuildId, player) ?? throw new PlaybackSessionExpiredException();
        return restoreAudioEffectsUseCase.ExecuteAsync(handle, cancellationToken);
    }

    private static PlaybackControlTarget Target(IDiscordMessage message, IDiscordMember? member)
    {
        var voice = member?.VoiceState?.Channel;
        return new(message.Channel.Guild.Id, voice?.Guild.Id, voice?.Id);
    }

    private static async Task<PresetAccess> ResolveAccessAsync(IDiscordMessage message, CancellationToken token)
    {
        var administrator = await message.Channel.Guild.GetMemberAsync(message.Author.Id)
            .WaitAsync(token);
        var permissions = administrator.ToDiscordMember().Permissions;
        return new(CanManagePreset(permissions), message.Author.Id, administrator.VoiceState?.Channel?.Id);
    }

    /// <summary>Checks guild management rather than channel-level permissions or voice membership alone.</summary>
    internal static bool CanManagePreset(DiscordPermissions permissions) =>
        permissions.HasPermission(DiscordPermission.ManageGuild)
        || permissions.HasPermission(DiscordPermission.Administrator);
}
