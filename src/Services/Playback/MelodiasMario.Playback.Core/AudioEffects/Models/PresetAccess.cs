namespace MelodiasMario.Playback.Core.AudioEffects.Models;

public sealed record PresetAccess(bool CanManage, ulong ActorId, ulong? VoiceChannelId);
