namespace MelodiasMario.Playback.Core.BotCommands;

public sealed class CommandKeyConflictException() : Exception("The command key was reused for a different request.");
