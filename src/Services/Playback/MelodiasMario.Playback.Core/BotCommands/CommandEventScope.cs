namespace MelodiasMario.Playback.Core.BotCommands;

/// <summary>Carries a guild-scoped mobile origin through an awaited command dispatch or direct write.</summary>
public sealed class CommandEventScope : IDisposable
{
    private static readonly AsyncLocal<CommandEventScope?> Current = new();
    private readonly CommandEventScope? previous;
    private readonly ulong guildId;
    private volatile string? operationId;

    /// <summary>Starts an isolated dispatch scope for the claimed command.</summary>
    public CommandEventScope(BotControlCommandRecord command) : this(command.GuildId, command.OriginOperationId)
    {
    }

    /// <summary>Starts a scope for an authorized guild write or command submission.</summary>
    public CommandEventScope(ulong guildId, string? operationId)
    {
        this.guildId = guildId;
        this.operationId = operationId;
        previous = Current.Value;
        Current.Value = this;
    }

    /// <summary>Returns the active operation only for writes to its own guild.</summary>
    public static string? OriginFor(ulong guildId)
    {
        var scope = Current.Value;

        return scope?.guildId == guildId ? scope.operationId : null;
    }

    /// <summary>Also clears the origin in work that inherited this context and outlives dispatch.</summary>
    public void Dispose()
    {
        operationId = null;
        Current.Value = previous;
    }
}
