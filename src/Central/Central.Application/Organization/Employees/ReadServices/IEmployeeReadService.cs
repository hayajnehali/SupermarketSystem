using Central.Application.Organization.Employees.DTOs;
using Central.Application.Organization.Employees.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.Employees.ReadServices;

/// <summary>Read-only employee queries that project straight to response models.</summary>
public interface IEmployeeReadService
{
    Task<Result<PagedResult<EmployeeSummaryResponse>>> SearchAsync(
        EmployeeFilter filter, CancellationToken cancellationToken);
    Task<Result<EmployeeResponse>> GetAsync(Guid employeeId, CancellationToken cancellationToken);
}
