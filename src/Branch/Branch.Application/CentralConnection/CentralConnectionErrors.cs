using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.CentralConnection;

/// <summary>
/// أخطاء الاتصال بالمركز.
/// </summary>
public static class CentralConnectionErrors
{
    public static readonly Error Unavailable = Error.Conflict(
        "CentralConnection.Unavailable", "Central cannot be reached now.");

    public static readonly Error KeyRejected = Error.Conflict(
        "CentralConnection.KeyRejected", "Central rejected the key of this branch.");

    public static readonly Error ClockDifference = Error.Conflict(
        "CentralConnection.ClockDifference", "The clock of this server differs too much from the clock of Central.");

    public static readonly Error TooManyAttempts = Error.Conflict(
        "CentralConnection.TooManyAttempts", "Too many attempts from this branch. Try again in a minute.");

    /// <summary>Central answered with an error that this branch does not translate.</summary>
    public static Error Refused(string code) => Error.Conflict(
        "CentralConnection.Refused", $"Central refused the request with '{code}'.");
}
