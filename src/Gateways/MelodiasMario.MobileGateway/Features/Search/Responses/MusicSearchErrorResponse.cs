namespace MelodiasMario.MobileGateway.Features.Search.Responses;

/// <summary>Public mobile JSON contract independent of internal Discovery responses.</summary>
public sealed record MusicSearchErrorResponse(string ErrorCode, string ErrorMessage);
