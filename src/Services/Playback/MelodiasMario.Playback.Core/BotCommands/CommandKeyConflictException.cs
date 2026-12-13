namespace DC_bot.Interface.Service.Persistence.BotControl;

public sealed class CommandKeyConflictException() : Exception("The command key was reused for a different request.");
