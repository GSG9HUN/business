namespace MelodiasMario.Playlists.Persistence;

/// <summary>Request-scoped origin for all catalog, snapshot and track transactions.</summary>
/// <param name="OperationId">Validated mobile origin, absent for independent writes.</param>
public sealed record PlaylistWriteOrigin(string? OperationId);
