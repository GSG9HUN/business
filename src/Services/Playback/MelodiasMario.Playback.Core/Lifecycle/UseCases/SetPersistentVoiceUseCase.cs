using MelodiasMario.Playback.Core.Lifecycle.Internal;
using MelodiasMario.Playback.Core.Lifecycle.Models;

namespace MelodiasMario.Playback.Core.Lifecycle.UseCases;

/// <summary>Serializes persistent preferences with recovery and leave. Disable preserves remembered channels.</summary>
public sealed class SetPersistentVoiceUseCase(IPersistentVoiceRepository persistentVoiceRepository, PersistentVoiceGate gate)
{
    public async Task<TwentyFourSevenSettingsRecord?> ExecuteAsync(ulong guildId, bool? enabled,
        ulong? voiceChannelId, ulong? textChannelId, Func<CancellationToken, Task<ulong?>>? joinAsync,
        CancellationToken cancellationToken)
    {
        if (!enabled.HasValue)
        {
            return await persistentVoiceRepository.GetTwentyFourSevenSettingsAsync(guildId, cancellationToken);
        }

        var mutex = gate.Get(guildId);
        await mutex.WaitAsync(cancellationToken);
        try
        {
            if (!enabled.Value)
            {
                await persistentVoiceRepository.SetTwentyFourSevenSettingsAsync(guildId, false, null, null, cancellationToken);
                return await persistentVoiceRepository.GetTwentyFourSevenSettingsAsync(guildId, cancellationToken);
            }

            if (voiceChannelId is null or 0 || textChannelId is null or 0 || joinAsync is null
                || await joinAsync(cancellationToken) != voiceChannelId)
            {
                return null;
            }

            cancellationToken.ThrowIfCancellationRequested();
            await persistentVoiceRepository.SetTwentyFourSevenSettingsAsync(guildId, true, voiceChannelId, textChannelId, cancellationToken);
            return new(true, voiceChannelId, textChannelId);
        }
        finally
        {
            gate.Invalidate(guildId);
            mutex.Release();
        }
    }
}
