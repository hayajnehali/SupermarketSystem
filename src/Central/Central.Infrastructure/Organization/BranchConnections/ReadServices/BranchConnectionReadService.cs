using Central.Application.Organization.BranchConnections.DTOs;
using Central.Application.Organization.BranchConnections.Errors;
using Central.Application.Organization.BranchConnections.Filters;
using Central.Application.Organization.BranchConnections.Models;
using Central.Application.Organization.BranchConnections.ReadServices;
using Central.Domain.Organization.BranchConnections;
using Central.Domain.Organization.Branches;
using Central.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Organization.BranchConnections.ReadServices;

/// <summary>
/// ينفّذ استعلامات حالة اتصال الفروع، ويتحقق من مفتاح الفرع مع كل طلب، دون تتبّع.
/// </summary>
public sealed class BranchConnectionReadService(
    IBaseRepository<BranchConnection> connections, IBaseRepository<Branch> branches) : IBranchConnectionReadService
{
    public async Task<Result<PagedResult<BranchConnectionSummaryResponse>>> SearchAsync(
        BranchConnectionFilter filter, CancellationToken cancellationToken)
    {
        var allConnections = connections.Query();
        var query = branches.Query().AsNoTracking();
        if (SearchTerm.Normalize(filter.Search) is { } term)
            query = query.Where(x => x.BranchCode.Contains(term) || x.Name.Arabic.Contains(term) || x.Name.English.Contains(term));

        var page = await query.OrderBy(x => x.BranchCode)
            .Select(x => new BranchConnectionSummaryResponse(
                x.Id, x.BranchCode, x.Name,
                allConnections.Where(c => c.BranchId == x.Id).SelectMany(c => c.Keys).Count(k => k.RevokedAtUtc == null),
                allConnections.Where(c => c.BranchId == x.Id).Select(c => c.LastSeenAtUtc).FirstOrDefault(),
                allConnections.Where(c => c.BranchId == x.Id).Select(c => c.AccessVersion).FirstOrDefault()))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<BranchConnectionSummaryResponse>>.Success(page);
    }

    public async Task<Result<BranchConnectionResponse>> GetAsync(Guid branchId, CancellationToken cancellationToken)
        => await connections.Query().AsNoTracking()
            .Where(x => x.BranchId == branchId)
            .Select(x => new BranchConnectionResponse(
                x.BranchId, x.LastSeenAtUtc, x.AccessVersion,
                x.Keys.OrderByDescending(k => k.IssuedAtUtc).ThenBy(k => k.Id)
                    .Select(k => new BranchConnectionKeyResponse(
                        k.Id, k.IssuedAtUtc, k.CreatedByUserId, k.RevokedAtUtc, k.RevokedByUserId))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken) is { } found
            ? Result<BranchConnectionResponse>.Success(found)
            : Result<BranchConnectionResponse>.Failure(BranchConnectionErrors.NotFound(branchId));

    public Task<VerifiedBranchKey?> VerifyKeyAsync(string keyHash, CancellationToken cancellationToken)
    {
        var activeBranches = branches.Query().Where(x => x.Status == BranchStatus.Active);
        return connections.Query().AsNoTracking()
            .Where(x => x.Keys.Any(k => k.KeyHash == keyHash && k.RevokedAtUtc == null)
                && activeBranches.Any(b => b.Id == x.BranchId))
            .Select(x => new VerifiedBranchKey(x.Id, x.BranchId))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
