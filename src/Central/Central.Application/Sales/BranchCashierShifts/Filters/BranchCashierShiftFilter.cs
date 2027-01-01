using Central.Domain.Sales.BranchCashierShifts;
using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.Sales.BranchCashierShifts.Filters;

/// <summary>Search criteria for the counted shifts of all branches; the end of the period is exclusive.</summary>
public sealed class BranchCashierShiftFilter : BaseFilter
{
    public Guid? BranchId { get; init; }
    public Guid? CashierEmployeeId { get; init; }
    public CashReviewStatus? ReviewStatus { get; init; }
    public DateTime? CountedFromUtc { get; init; }
    public DateTime? CountedToUtc { get; init; }
}
