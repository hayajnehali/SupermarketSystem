using System.Security.Cryptography;
using Central.Application.Abstractions;
using Central.Application.Organization.BranchAccess.ReadServices;
using Central.Application.Organization.BranchConnections.Errors;
using Central.Application.Organization.BranchConnections.Repositories;
using Supermarket.Application.Shared.Results;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Contracts.Integration.BranchAccess;

namespace Central.Application.Organization.BranchAccess.Services;

/// <summary>
/// ينشر للفرع المتصل موظفيه وصلاحياتهم وأجهزته؛ يرسل المحتوى عند تغيّره فقط، ويجدد وقت التحقق في كل مرة (TD-41).
/// </summary>
public sealed class BranchAccessService(
    IBranchConnectionRepository connections,
    IBranchAccessReadService reads,
    ICentralUnitOfWork unitOfWork,
    IClock clock,
    ICurrentActor actor)
{
    /// <summary>The longest time that a branch may rely on one verification (OFF-003).</summary>
    private static readonly TimeSpan Validity = TimeSpan.FromHours(24);

    public async Task<Result<BranchAccessSnapshotResponse>> PublishAccessSnapshotAsync(
        BranchAccessSnapshotRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var branchId = actor.RequireBranchId();
        if (await connections.GetByBranchAsync(branchId, cancellationToken) is not { } connection)
            return Result<BranchAccessSnapshotResponse>.Failure(BranchConnectionErrors.NotFound(branchId));

        var now = clock.UtcNow.UtcDateTime;
        var payload = BranchAccessSerializer.Serialize(await reads.GetAccessContentAsync(branchId, now, cancellationToken));
        var hash = Convert.ToHexString(SHA256.HashData(payload));
        var version = connection.PublishAccess(hash, now);
        var commit = await unitOfWork.CommitAsync(cancellationToken);
        if (!commit.IsSuccess)
            return Result<BranchAccessSnapshotResponse>.Failure(commit.Errors);

        var isKnown = request.KnownVersion == version && request.KnownHash == hash;
        return Result<BranchAccessSnapshotResponse>.Success(new BranchAccessSnapshotResponse(
            version, hash, now, now + Validity, isKnown ? null : payload));
    }
}
