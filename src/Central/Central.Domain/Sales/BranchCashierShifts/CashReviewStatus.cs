namespace Central.Domain.Sales.BranchCashierShifts;

/// <summary>
/// أين وصلت مراجعة المركز لنقد الوردية.
/// </summary>
public enum CashReviewStatus : byte
{
    /// <summary>The branch has not explained the difference yet.</summary>
    AwaitsReason = 1,
    /// <summary>The cash matched, so nobody has to look at it.</summary>
    NotNeeded = 2,
    AwaitsReview = 3,
    UnderInvestigation = 4,
    Approved = 5
}
