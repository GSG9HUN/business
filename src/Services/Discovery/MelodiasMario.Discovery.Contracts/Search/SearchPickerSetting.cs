using System.Text.Json.Serialization;

namespace MelodiasMario.Discovery.Contracts.Search;

/// <summary>Omitting the flag must never silently disable a user's picker.</summary>
public sealed record SearchPickerSetting([property: JsonRequired] bool Enabled);
