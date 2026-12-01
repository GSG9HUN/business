namespace API.Services.GuildSettings.Models;

/// <summary>Fresh Discord guild context and available DJ roles for the authenticated member.</summary>
/// <param name="Name">Current guild name.</param>
/// <param name="CanManage">Whether the member owns or can manage the guild.</param>
/// <param name="Roles">Guild-local roles other than everyone.</param>
public sealed record GuildSettingsAccess(string Name, bool CanManage, IReadOnlyList<GuildSettingsRole> Roles);
