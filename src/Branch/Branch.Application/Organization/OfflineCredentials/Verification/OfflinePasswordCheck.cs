namespace Branch.Application.Organization.OfflineCredentials.Verification;

/// <summary>The result of checking a password against protected data.</summary>
public enum OfflinePasswordCheck
{
    Matches,
    DoesNotMatch,

    /// <summary>The data was changed, belongs to someone else, or was made with a key that this computer no longer has.</summary>
    Unreadable
}
