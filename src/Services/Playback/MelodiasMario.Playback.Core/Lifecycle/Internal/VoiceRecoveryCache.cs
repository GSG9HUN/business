using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using MelodiasMario.Playback.Core.Lifecycle.Models;

namespace MelodiasMario.Playback.Core.Lifecycle.Internal;

/// <summary>Stores persistent voice preferences and retry deadlines per guild.</summary>
/// <param name="clock">Supplies the time used for preference expiry and retry deadlines.</param>
public sealed class VoiceRecoveryCache(TimeProvider clock)
{
    private readonly ConcurrentDictionary<ulong, Preference> _preferences = new();
    private readonly ConcurrentDictionary<ulong, DateTimeOffset> _retryAfter = new();

    /// <summary>Associates a settings snapshot with the gate revision at which it was read.</summary>
    private sealed record Preference(long Revision, DateTimeOffset ExpiresAt, TwentyFourSevenSettingsRecord Settings);

    /// <summary>Returns a cached snapshot only while its revision and lifetime are valid.</summary>
    internal bool TryGetPreferences(ulong guildId, long revision, [NotNullWhen(true)] out TwentyFourSevenSettingsRecord? settings)
    {
        if (_preferences.TryGetValue(guildId, out var cached)
            && cached.Revision == revision
            && clock.GetUtcNow() < cached.ExpiresAt)
        {
            settings = cached.Settings;
            return true;
        }

        settings = null;
        return false;
    }

    /// <summary>Caches the confirmed guild settings for one minute.</summary>
    internal void SetPreferences(ulong guildId, long revision, TwentyFourSevenSettingsRecord settings)
    {
        _preferences[guildId] = new Preference(revision, clock.GetUtcNow().AddMinutes(1), settings);
    }

    /// <summary>A preference change invalidates both the old settings and their retry delay.</summary>
    internal bool CanRetry(ulong guildId, long revision)
    {
        if (_preferences.TryGetValue(guildId, out var cached) && cached.Revision != revision)
        {
            Forget(guildId);
            return true;
        }

        return !_retryAfter.TryGetValue(guildId, out var deadline) || clock.GetUtcNow() >= deadline;
    }

    /// <summary>Delays the next recovery attempt for this guild.</summary>
    internal void ScheduleRetry(ulong guildId, TimeSpan delay)
    {
        _retryAfter[guildId] = clock.GetUtcNow().Add(delay);
    }

    /// <summary>Removes the retry deadline after a successful recovery pass.</summary>
    internal void ClearRetry(ulong guildId)
    {
        _retryAfter.TryRemove(guildId, out _);
    }

    /// <summary>Clears cached preferences and pending retries when a guild leaves or changes its settings.</summary>
    public void Forget(ulong guildId)
    {
        _preferences.TryRemove(guildId, out _);
        ClearRetry(guildId);
    }
}
