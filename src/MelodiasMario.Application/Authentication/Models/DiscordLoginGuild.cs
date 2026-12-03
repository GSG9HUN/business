namespace MelodiasMario.Application.Authentication.Models;

/// <summary>Carries resolved guild membership while deferring identifier parsing until user synchronization completes.</summary>
public sealed record DiscordLoginGuild(string Id, string Name, string? Icon, ulong Permissions, bool Owner);
