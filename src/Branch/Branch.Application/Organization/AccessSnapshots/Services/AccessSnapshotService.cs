using Branch.Application.Abstractions;
using Branch.Application.CentralConnection;
using Branch.Application.Organization.AccessSnapshots.Repositories;
using Branch.Domain.Organization.BranchAccessSnapshots;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Contracts.Integration.BranchAccess;

namespace Branch.Application.Organization.AccessSnapshots.Services;

/// <summary>
/// يطلب من المركز موظفي الفرع وصلاحياتهم وأجهزته، ويفعّل النسخة الجديدة بدل السابقة في حفظ واحد (TD-41 وTD-61).
/// </summary>
/// <remarks>
/// A payload that breaks the contract throws and changes nothing, so the previous snapshot stays active until it expires.
/// </remarks>
public sealed class AccessSnapshotService(
    ICentralConnection central,
    IBranchAccessSnapshotRepository snapshots,
    IBranchUnitOfWork unitOfWork,
    IClock clock)
{
    /// <summary>A larger difference would make every time limit of the branch wrong.</summary>
    private static readonly TimeSpan MaxClockDifference = TimeSpan.FromMinutes(5);

    public async Task<Result<AccessSnapshotOutcome>> SynchronizeAsync(CancellationToken cancellationToken = default)
    {
        var active = await snapshots.GetActiveAsync(cancellationToken);
        var answer = await central.GetAccessSnapshotAsync(
            new BranchAccessSnapshotRequest(active?.SourceVersion, active?.PayloadHash), cancellationToken);
        if (!answer.IsSuccess)
            return Result<AccessSnapshotOutcome>.Failure(answer.Errors);

        var published = answer.Data;
        var now = clock.UtcNow.UtcDateTime;
        if ((now - published.VerifiedAtUtc).Duration() > MaxClockDifference)
            return Result<AccessSnapshotOutcome>.Failure(CentralConnectionErrors.ClockDifference);

        if (published.Payload is null)
        {
            if (active is null || active.SourceVersion != published.Version || active.PayloadHash != published.PayloadHash)
                throw new InvalidOperationException("Central confirmed an access version that this branch does not have.");
            active.ConfirmVerified(published.VerifiedAtUtc, published.ValidUntilUtc);
        }
        else
        {
            // The clock of the branch can be slightly behind the clock of Central.
            var appliedAt = now > published.VerifiedAtUtc ? now : published.VerifiedAtUtc;
            var next = Receive(published, published.Payload, active, appliedAt);
            active?.Deactivate(appliedAt);
            next.Activate(appliedAt);
            snapshots.Add(next);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<AccessSnapshotOutcome>.Success(
            published.Payload is null ? AccessSnapshotOutcome.Confirmed : AccessSnapshotOutcome.Activated);
    }

    private static BranchAccessSnapshot Receive(
        BranchAccessSnapshotResponse published, byte[] payload, BranchAccessSnapshot? active, DateTime appliedAtUtc)
    {
        var content = BranchAccessSerializer.Read(payload);
        if (content.SchemaVersion != BranchAccessSerializer.SchemaVersion)
            throw new InvalidOperationException($"Access schema version {content.SchemaVersion} is not supported.");
        if (active is not null && active.BranchId != content.BranchId)
            throw new InvalidOperationException("The branch key belongs to another branch than the data of this server.");
        if (active is not null && published.Version <= active.SourceVersion)
            throw new InvalidOperationException("Central sent an access version that is not newer than the active one.");

        var snapshot = BranchAccessSnapshot.Receive(content.BranchId, published.Version, published.VerifiedAtUtc,
            published.VerifiedAtUtc, appliedAtUtc, published.ValidUntilUtc, payload, published.PayloadHash);
        foreach (var employee in content.Employees)
            snapshot.AddEmployee(employee.EmployeeId, employee.EmployeeNumber, employee.FullName,
                SnapshotEmploymentStatus.Active, employee.EffectiveAtUtc);
        foreach (var permission in content.Permissions)
            snapshot.AddPermission(permission.EmployeeId, content.BranchId, permission.PermissionCode,
                SnapshotPermissionEffect.Granted, permission.EffectiveFromUtc, permission.EffectiveToUtc);
        foreach (var device in content.Devices)
            snapshot.AddDevice(device.DeviceId, device.DeviceCode, (SnapshotDeviceType)device.DeviceType,
                SnapshotDeviceStatus.Active, device.CredentialThumbprint, device.EffectiveAtUtc);
        return snapshot;
    }
}
