using Branch.Domain.Pos.Shifts.CashierShifts;
using Supermarket.BuildingBlocks.Paging;

namespace Branch.Application.Pos.Shifts.CashierShifts.Filters;

/// <summary>Search criteria for shifts; the end of the period is exclusive.</summary>
public sealed class CashierShiftFilter : BaseFilter
{
    public Guid? CashierEmployeeId { get; init; }
    public CashierShiftStatus? Status { get; init; }
    public DateTime? OpenedFromUtc { get; init; }
    public DateTime? OpenedToUtc { get; init; }
}
