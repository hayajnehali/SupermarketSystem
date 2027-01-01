using Branch.Application.Abstractions;
using Branch.Application.CentralConnection;
using Branch.Application.Organization.AccessSnapshots.Repositories;
using Branch.Application.Organization.BranchClocks.Services;
using Branch.Application.Organization.EmployeeSessions.Repositories;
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
    IBranchEmployeeSessionRepository sessions,
    BranchClockService branchClock,
    IBranchUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<AccessSnapshotOutcome>> CopyAccessSnapshotFromCentralAsync(CancellationToken cancellationToken = default)
    {
        var active = await snapshots.GetActiveAsync(BranchAccessParts.None, cancellationToken);
        var answer = await central.GetAccessSnapshotAsync(
            new BranchAccessSnapshotRequest(active?.SourceVersion, active?.PayloadHash), cancellationToken);
        if (!answer.IsSuccess)
            return Result<AccessSnapshotOutcome>.Failure(answer.Errors);

        var now = clock.UtcNow.UtcDateTime;
        if ((now - answer.Data.VerifiedAtUtc).Duration() > CentralClock.MaxDifference)
            return Result<AccessSnapshotOutcome>.Failure(CentralConnectionErrors.ClockDifference);
        var published = AlignTimesWithBranchClock(answer.Data, now);

        Guid branchId;
        if (published.Payload is null)
        {
            if (active is null || active.SourceVersion != published.Version || active.PayloadHash != published.PayloadHash)
                throw new InvalidOperationException("Central confirmed an access version that this branch does not have.");
            active.ConfirmVerified(published.VerifiedAtUtc, published.ValidUntilUtc);
            branchId = active.BranchId;
        }
        else
        {
            var next = CreateSnapshotFromCentral(published, published.Payload, active, now);
            active?.Deactivate(now);
            next.Activate(now);
            branchId = next.BranchId;
            snapshots.Add(next);
            // One save for both, so that no open session is left on a snapshot that is no longer active (TD-41).
            foreach (var session in await sessions.GetNotRevokedAsync(cancellationToken))
                session.ContinueWith(next, now);
        }

        await branchClock.StageTimeConfirmedByCentralAsync(branchId, now, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<AccessSnapshotOutcome>.Success(
            published.Payload is null ? AccessSnapshotOutcome.Confirmed : AccessSnapshotOutcome.Activated);
    }

    // The clock of Central can be slightly ahead. A verification in the future would make every session invalid until
    // the branch reaches it, so both times move back by the difference.
    private static BranchAccessSnapshotResponse AlignTimesWithBranchClock(BranchAccessSnapshotResponse published, DateTime now)
        => published.VerifiedAtUtc <= now ? published : published with
        {
            VerifiedAtUtc = now, ValidUntilUtc = published.ValidUntilUtc - (published.VerifiedAtUtc - now)
        };

    private static BranchAccessSnapshot CreateSnapshotFromCentral(
        BranchAccessSnapshotResponse published, byte[] payload, BranchAccessSnapshot? active, DateTime appliedAtUtc)
    {
        var content = BranchAccessSerializer.Deserialize(payload);
        if (content.SchemaVersion != BranchAccessSerializer.SchemaVersion)
            throw new InvalidOperationException($"Access schema version {content.SchemaVersion} is not supported.");
        if (active is not null && active.BranchId != content.BranchId)
            throw new InvalidOperationException("The branch key belongs to another branch than the data of this server.");
        if (active is not null && published.Version <= active.SourceVersion)
            throw new InvalidOperationException("Central sent an access version that is not newer than the active one.");

        var snapshot = BranchAccessSnapshot.CreateFromCentral(content.BranchId, content.BranchCode, content.TimeZoneId, published.Version, published.VerifiedAtUtc,
            published.VerifiedAtUtc, appliedAtUtc, published.ValidUntilUtc, payload, published.PayloadHash);
        foreach (var employee in content.Employees)
            snapshot.AddEmployee(employee.EmployeeId, employee.EmployeeNumber, employee.FullName,
                SnapshotEmploymentStatus.Active, employee.EffectiveAtUtc, employee.PasswordChangedAtUtc);
        foreach (var permission in content.Permissions)
            snapshot.AddPermission(permission.EmployeeId, content.BranchId, permission.PermissionCode,
                SnapshotPermissionEffect.Granted, permission.EffectiveFromUtc, permission.EffectiveToUtc);
        foreach (var device in content.Devices)
            snapshot.AddDevice(device.DeviceId, device.DeviceCode, (SnapshotDeviceType)device.DeviceType,
                SnapshotDeviceStatus.Active, device.CredentialThumbprint, device.EffectiveAtUtc);
        return snapshot;
    }
}
