namespace MelodiasMario.Identity.Core.Profile.Models;

public sealed record ProfileSettingsUpdateResult(
    ProfileSettingsUpdateStatus Status,
    ProfileSettings? Settings);
