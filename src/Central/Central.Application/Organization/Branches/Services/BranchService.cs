using Central.Application.Abstractions;
using Central.Application.Organization.Branches.Errors;
using Central.Application.Organization.Branches.Repositories;
using Central.Application.Organization.Branches.Requests;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Central.Domain.Organization.Branches;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Central.Application.Organization.Branches.Services;

/// <summary>
/// ينسّق إنشاء الفروع وتعديلها وإيقافها؛ جلسات الفرع الموقوف تنتهي عند أول طلب لأن صلاحيتها تُفحص مع كل طلب.
/// </summary>
public sealed class BranchService(
    IBranchRepository branches,
    ICentralUnitOfWork unitOfWork,
    IClock clock,
    ICurrentActor actor,
    RequestValidator validator)
{
    public async Task<Result<Guid>> CreateAsync(CreateBranchRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return Result<Guid>.Failure(validation.Errors);
        if (!IsKnownTimeZone(request.TimeZoneId))
            return Result<Guid>.Failure(BranchErrors.UnknownTimeZone(request.TimeZoneId));

        var created = ApplicationResults.RunDomainAction(BranchErrors.RuleViolation, () => Branch.Create(
            request.BranchCode, request.Name, request.TimeZoneId, actor.RequireUserId(), clock.UtcNow.UtcDateTime,
            request.Phone, request.Email, request.Address));
        if (!created.IsSuccess)
            return Result<Guid>.Failure(created.Errors);
        if (await branches.ExistsByCodeAsync(request.BranchCode, cancellationToken))
            return Result<Guid>.Failure(BranchErrors.CodeInUse(request.BranchCode));

        branches.Add(created.Data);
        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess ? Result<Guid>.Success(created.Data.Id) : Result<Guid>.Failure(commit.Errors);
    }

    public async Task<Result> UpdateAsync(
        Guid branchId, UpdateBranchRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;
        if (!IsKnownTimeZone(request.TimeZoneId))
            return Result.Failure(BranchErrors.UnknownTimeZone(request.TimeZoneId));

        return await LoadChangeAndSaveAsync(branchId, branch => branch.UpdateContact(
            request.Name, request.TimeZoneId, request.Phone, request.Email, request.Address), cancellationToken);
    }

    public Task<Result> SuspendAsync(Guid branchId, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(branchId, branch => branch.Suspend(), cancellationToken);

    public Task<Result> ReactivateAsync(Guid branchId, CancellationToken cancellationToken = default)
        => LoadChangeAndSaveAsync(branchId, branch => branch.Reactivate(), cancellationToken);

    private async Task<Result> LoadChangeAndSaveAsync(Guid branchId, Action<Branch> change, CancellationToken cancellationToken)
    {
        if (await branches.GetByIdAsync(branchId, cancellationToken) is not { } branch)
            return Result.Failure(BranchErrors.NotFound(branchId));

        var changed = ApplicationResults.RunDomainAction(BranchErrors.RuleViolation, () => change(branch));
        return changed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : changed;
    }

    private static bool IsKnownTimeZone(string timeZoneId) => TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _);
}
