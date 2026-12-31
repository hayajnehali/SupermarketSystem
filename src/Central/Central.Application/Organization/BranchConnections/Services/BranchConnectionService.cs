using Central.Application.Abstractions;
using Central.Application.Organization.BranchConnections.DTOs;
using Central.Application.Organization.BranchConnections.Errors;
using Central.Application.Organization.BranchConnections.Repositories;
using Central.Application.Organization.Branches.Repositories;
using Supermarket.Application.Shared.Results;
using Central.Domain.Organization.BranchConnections;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Security;
using Supermarket.BuildingBlocks.Time;

namespace Central.Application.Organization.BranchConnections.Services;

/// <summary>
/// ينسّق إصدار مفاتيح الفروع وإلغاءها؛ يعيد المفتاح مرة واحدة ويحفظ بصمته فقط.
/// </summary>
public sealed class BranchConnectionService(
    IBranchConnectionRepository connections,
    IBranchRepository branches,
    ICentralUnitOfWork unitOfWork,
    IClock clock,
    ICurrentActor actor)
{
    public async Task<Result<IssuedBranchKeyResponse>> IssueKeyAsync(Guid branchId, CancellationToken cancellationToken = default)
    {
        if (!await branches.IsActiveByIdAsync(branchId, cancellationToken))
            return Result<IssuedBranchKeyResponse>.Failure(BranchConnectionErrors.BranchNotAvailable);

        var connection = await connections.GetWithKeysAsync(branchId, cancellationToken);
        if (connection is null)
        {
            connection = BranchConnection.Create(branchId);
            connections.Add(connection);
        }

        var key = SecretToken.NewKey();
        var issued = ApplicationResults.RunDomainAction(BranchConnectionErrors.RuleViolation,
            () => connection.IssueKey(SecretToken.Hash(key), clock.UtcNow.UtcDateTime));
        if (!issued.IsSuccess)
            return Result<IssuedBranchKeyResponse>.Failure(issued.Errors);

        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess
            ? Result<IssuedBranchKeyResponse>.Success(new IssuedBranchKeyResponse(issued.Data, key))
            : Result<IssuedBranchKeyResponse>.Failure(commit.Errors);
    }

    public async Task<Result> RevokeKeyAsync(Guid branchId, Guid keyId, CancellationToken cancellationToken = default)
    {
        if (await connections.GetWithKeysAsync(branchId, cancellationToken) is not { } connection)
            return Result.Failure(BranchConnectionErrors.NotFound(branchId));

        var revoked = ApplicationResults.RunDomainAction(BranchConnectionErrors.RuleViolation,
            () => connection.RevokeKey(keyId, actor.RequireUserId(), clock.UtcNow.UtcDateTime));
        return revoked.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : revoked;
    }
}
