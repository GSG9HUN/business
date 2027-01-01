namespace MelodiasMario.Identity.Api.Models;

/// <summary>Numeric patch outcome with settings only when the update succeeds.</summary>
internal sealed record SettingsUpdateReply(int Status, SettingsReply? Settings);
