# Filters

Shared, SDK-independent equalizer conversion and JSON persistence rules for the bot and API.

## Overview

EqualizerGainConverter keeps editor bounds, native gain bounds and curve parameters as private named constants. The normalization divisor is derived from the curve base; validation, the requested exponential formula, inverse conversion and rounding behavior are unchanged.

- The editor uses whole decibels from -12 to +12.
- Native Lavalink gain is valid from -0.25 to +1; conversion uses `(4^(x/12) - 1) / 3`.
- The inverse is 12 * log(3 * gain + 1) / log(4), rounded to the nearest whole editor value. The endpoints are -12 -> -0.25, 0 -> 0 and +12 -> +1.
- New definitions use `equalizerUnit: "dB"` and integer `gainDb` fields. Other filters remain intact.

## Components

### EqualizerGainConverter

**File:** `EqualizerGainConverter.cs`

**Purpose:** Converts between editor decibels and native gains. The application uses the requested exponential control curve with dB-labelled editor values; it is not a calibrated acoustic-decibel mapping.

**Methods:**

```csharp
public static float ToLavalinkGain(int decibels);
public static int ToDecibels(float lavalinkGain);
```

**Validation Checks:**

- Rejects nonfinite or invalid native gains.
- Rejects editor values outside -12..12.
- Rounds display values away from zero at midpoints.

---

### AudioEffectsStorageCodec

**File:** `AudioEffectsStorageCodec.cs`

**Purpose:** Normalizes new snapshots and version-two presets to integer dB, preserving unrelated JSON fields. Legacy untagged snapshots are converted when read; version-one presets retain their native gains when applied.

**Methods:**

```csharp
public static string NormalizeDecibels(string definitionJson);
public static string ToLavalinkFilters(string definitionJson);
```

**Validation Checks:**

- Rejects duplicate or invalid band indices.
- Rejects fractional, mixed-unit and out-of-range dB entries.
- Decoding requires an explicit dB marker.

## Related Components

- `API/Handlers/Playback/AudioEffectsHandlers.cs` - Normalizes authenticated snapshot reads.
- `DC bot/Service/Music/Playback/PlaybackFilterService.cs` - Converts commands, writes definitions and decodes presets.
- [Lavalink Equalizer](https://lavalink.dev/api/rest/#equalizer) - Native gain contract.
