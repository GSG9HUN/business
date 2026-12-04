namespace MelodiasMario.Identity.Core.Authentication;

/// <summary>
/// Creates short-lived OAuth state and consumes each value at most once.
/// </summary>
public interface IOAuthStateStore
{
    string Create();

    bool Consume(string state);
}
