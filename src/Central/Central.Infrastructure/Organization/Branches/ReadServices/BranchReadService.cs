using System.Linq.Expressions;
using Central.Application.Organization.Branches.DTOs;
using Central.Application.Organization.Branches.Errors;
using Central.Application.Organization.Branches.Filters;
using Central.Application.Organization.Branches.ReadServices;
using Central.Domain.Organization.Branches;
using Central.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Organization.Branches.ReadServices;

/// <summary>
/// ينفّذ استعلامات قراءة الفروع بإسقاط مباشر إلى نماذج الاستجابة ودون تتبّع.
/// </summary>
public sealed class BranchReadService(IBaseRepository<Branch> branches) : IBranchReadService
{
    private static readonly Expression<Func<Branch, BranchResponse>> ToBranch = x =>
        new BranchResponse(x.Id, x.BranchCode, x.Name, x.TimeZoneId, x.Phone, x.Email, x.Address, x.Status);

    public async Task<Result<PagedResult<BranchResponse>>> SearchAsync(BranchFilter filter, CancellationToken cancellationToken)
    {
        var query = branches.Query().AsNoTracking();
        if (filter.Status is { } status)
            query = query.Where(x => x.Status == status);
        if (SearchTerm.Normalize(filter.Search) is { } term)
            query = query.Where(x => x.BranchCode.Contains(term) || x.Name.Arabic.Contains(term) || x.Name.English.Contains(term));

        var page = await query.OrderBy(x => x.BranchCode).Select(ToBranch).ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<BranchResponse>>.Success(page);
    }

    public async Task<Result<BranchResponse>> GetAsync(Guid branchId, CancellationToken cancellationToken)
        => await branches.Query().AsNoTracking().Where(x => x.Id == branchId).Select(ToBranch)
            .FirstOrDefaultAsync(cancellationToken) is { } found
            ? Result<BranchResponse>.Success(found)
            : Result<BranchResponse>.Failure(BranchErrors.NotFound(branchId));
}
