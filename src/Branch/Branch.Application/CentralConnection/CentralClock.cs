using Branch.Domain.Organization.BranchClocks;

namespace Branch.Application.CentralConnection;

/// <summary>
/// The allowed difference between the clocks of the branch and Central; a larger one would make every time limit wrong.
/// </summary>
internal static class CentralClock
{
    public static readonly TimeSpan MaxDifference = BranchClock.MaximumDifference;
}
