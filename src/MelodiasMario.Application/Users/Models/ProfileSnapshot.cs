using MelodiasMario.Interface.Service.Persistence.Models.MobileApps;
using MelodiasMario.Interface.Service.Persistence.Models.MobileAppUserSettings;

namespace MelodiasMario.Application.Users.Models;

/// <summary>Carries persisted profile identity and settings before host presentation mapping.</summary>
public sealed record ProfileSnapshot(MobileAppUserRecord User, MobileAppUserSettingsRecord Settings);
