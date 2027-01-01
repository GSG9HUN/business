namespace MelodiasMario.Identity.Api.Models;

/// <summary>Identity and settings returned for an existing profile.</summary>
internal sealed record ProfileReply(UserReply User, SettingsReply Settings);
