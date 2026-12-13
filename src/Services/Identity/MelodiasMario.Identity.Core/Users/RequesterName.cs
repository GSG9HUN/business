namespace MelodiasMario.Identity.Core.Users;

/// <summary>Discord mentions must never become mobile labels.</summary>
public static class RequesterName
{
    public static string? Plain(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("<@", StringComparison.Ordinal) ? null : trimmed;
    }
}
