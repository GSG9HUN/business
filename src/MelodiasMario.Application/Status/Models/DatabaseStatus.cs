namespace MelodiasMario.Application.Status.Models;

/// <summary>Carries database connectivity and the existing diagnostic failure message.</summary>
public sealed record DatabaseStatus(bool IsAvailable, string? ErrorMessage);
