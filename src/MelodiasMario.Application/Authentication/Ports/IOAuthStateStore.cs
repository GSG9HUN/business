namespace MelodiasMario.Application.Authentication.Ports;

/// <summary>Stores expiring OAuth callback state.</summary>
public interface IOAuthStateStore
{
    /// <summary>Creates a callback state.</summary>
    string Create();

    /// <summary>Consumes a valid callback state.</summary>
    bool Consume(string state);
}
