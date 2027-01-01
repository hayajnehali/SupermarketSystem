using Branch.Domain.Organization.OfflineCredentials;

namespace Branch.Application.Organization.OfflineCredentials.Verification;

/// <summary>
/// Makes and checks the protected data of an offline sign-in. The password itself is never stored or logged (TD-65).
/// </summary>
public interface IOfflinePasswordVerifier
{
    /// <summary>False when offline sign-in is turned off, or this computer cannot protect the data.</summary>
    bool IsAvailable { get; }

    /// <summary>Null when the data cannot be protected now; the reason is in the log.</summary>
    byte[]? Protect(string password, OfflineCredentialBinding binding);

    OfflinePasswordCheck Check(string password, byte[] protectedVerifier, OfflineCredentialBinding binding);

    /// <summary>Works as long as a real check, so that the response time does not tell which employees exist.</summary>
    void CheckNobody(string password);
}
