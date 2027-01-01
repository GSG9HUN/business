namespace MelodiasMario.MobileGateway.Constants;

/// <summary>Defines the request key accepted by mobile commands and queue saves.</summary>
internal static class IdempotencyKeys
{
    internal const string Header = "Idempotency-Key";
    internal const int MaximumLength = 128;
}
