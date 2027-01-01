using System.Security.Cryptography;
using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Organization.BranchAccessSnapshots;

/// <summary>
/// حالة الموظف المحفوظة في لقطة الوصول المحلية للفرع.
/// </summary>
public enum SnapshotEmploymentStatus : byte { Active = 1, Suspended = 2, Ended = 3 }
/// <summary>
/// نوع الجهاز كما اعتمده المركز وحفظه في لقطة الفرع.
/// </summary>
public enum SnapshotDeviceType : byte { Pos = 1, Printer = 2, Scale = 3, NetworkDevice = 4, Other = 5 }
/// <summary>
/// الحالة المحفوظة للجهاز المسجل في اللقطة المركزية.
/// </summary>
public enum SnapshotDeviceStatus : byte { Pending = 1, Active = 2, Suspended = 3, Revoked = 4 }
/// <summary>
/// نتيجة الصلاحية النهائية في اللقطة؛ والصلاحية الغائبة مرفوضة افتراضياً.
/// </summary>
public enum SnapshotPermissionEffect : byte { Granted = 1, Denied = 2 }

/// <summary>
/// موظف مصرح به في لقطة الفرع دون بيانات اعتماد أو بيانات موارد بشرية حساسة.
/// </summary>
public sealed class BranchAccessSnapshotEmployee : EntityBase
{
    private BranchAccessSnapshotEmployee() { }
    public Guid BranchAccessSnapshotId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public string EmployeeNumber { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public SnapshotEmploymentStatus EmploymentStatus { get; private set; }
    public DateTime SnapshotEffectiveAtUtc { get; private set; }
    /// <summary>When Central last changed the password, by the clock of Central; null when Central does not know.</summary>
    public DateTime? PasswordChangedAtUtc { get; private set; }

    internal static BranchAccessSnapshotEmployee Create(Guid snapshotId, Guid employeeId, string employeeNumber, string displayName,
        SnapshotEmploymentStatus status, DateTime effectiveAtUtc, DateTime? passwordChangedAtUtc)
    {
        EnsureIdentity(employeeId, nameof(employeeId)); EnsureRequiredText(employeeNumber, 30, nameof(employeeNumber));
        EnsureRequiredText(displayName, 200, nameof(displayName));
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status));
        EnsureUtc(effectiveAtUtc, nameof(effectiveAtUtc));
        if (passwordChangedAtUtc is { } changedAt) EnsureUtc(changedAt, nameof(passwordChangedAtUtc));
        return new() { BranchAccessSnapshotId = snapshotId, EmployeeId = employeeId, EmployeeNumber = employeeNumber, DisplayName = displayName,
            EmploymentStatus = status, SnapshotEffectiveAtUtc = effectiveAtUtc, PasswordChangedAtUtc = passwordChangedAtUtc };
    }
    private static void EnsureIdentity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void EnsureRequiredText(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}

/// <summary>
/// نتيجة صلاحية نهائية لموظف داخل لقطة الوصول؛ والغياب يعني الرفض.
/// </summary>
public sealed class BranchAccessSnapshotPermission : EntityBase
{
    private BranchAccessSnapshotPermission() { }
    public Guid BranchAccessSnapshotId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public Guid BranchId { get; private set; }
    public string PermissionCode { get; private set; } = string.Empty;
    public SnapshotPermissionEffect Effect { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }

    internal static BranchAccessSnapshotPermission Create(Guid snapshotId, Guid employeeId, Guid branchId, string permissionCode,
        SnapshotPermissionEffect effect, DateTime fromUtc, DateTime? toUtc)
    {
        if (employeeId == Guid.Empty || branchId == Guid.Empty) throw new ArgumentException("Employee and Branch identities are required.");
        ArgumentException.ThrowIfNullOrWhiteSpace(permissionCode);
        if (permissionCode.Length > 100) throw new ArgumentOutOfRangeException(nameof(permissionCode));
        if (!Enum.IsDefined(effect)) throw new ArgumentOutOfRangeException(nameof(effect));
        EnsureUtc(fromUtc, nameof(fromUtc)); if (toUtc.HasValue) { EnsureUtc(toUtc.Value, nameof(toUtc)); if (toUtc <= fromUtc) throw new ArgumentOutOfRangeException(nameof(toUtc)); }
        return new() { BranchAccessSnapshotId = snapshotId, EmployeeId = employeeId, BranchId = branchId, PermissionCode = permissionCode,
            Effect = effect, EffectiveFromUtc = fromUtc, EffectiveToUtc = toUtc };
    }
    internal bool IsGrantedAt(DateTime atUtc) => Effect == SnapshotPermissionEffect.Granted && atUtc >= EffectiveFromUtc && (!EffectiveToUtc.HasValue || atUtc < EffectiveToUtc.Value);
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}

/// <summary>
/// جهاز معتمد في لقطة الفرع يحفظ البصمة العامة دون أسرار أو مفاتيح خاصة.
/// </summary>
public sealed class BranchAccessSnapshotDevice : EntityBase
{
    private BranchAccessSnapshotDevice() { }
    public Guid BranchAccessSnapshotId { get; private set; }
    public Guid DeviceId { get; private set; }
    public string DeviceCode { get; private set; } = string.Empty;
    public SnapshotDeviceType DeviceType { get; private set; }
    public SnapshotDeviceStatus DeviceStatus { get; private set; }
    public string? CredentialThumbprint { get; private set; }
    public DateTime SnapshotEffectiveAtUtc { get; private set; }

    internal static BranchAccessSnapshotDevice Create(Guid snapshotId, Guid deviceId, string deviceCode, SnapshotDeviceType type,
        SnapshotDeviceStatus status, string? thumbprint, DateTime effectiveAtUtc)
    {
        if (deviceId == Guid.Empty) throw new ArgumentException("Device identity cannot be empty.", nameof(deviceId));
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceCode); if (deviceCode.Length > 50) throw new ArgumentOutOfRangeException(nameof(deviceCode));
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status));
        if (thumbprint?.Length > 128) throw new ArgumentOutOfRangeException(nameof(thumbprint));
        EnsureUtc(effectiveAtUtc, nameof(effectiveAtUtc));
        return new() { BranchAccessSnapshotId = snapshotId, DeviceId = deviceId, DeviceCode = deviceCode, DeviceType = type, DeviceStatus = status,
            CredentialThumbprint = thumbprint, SnapshotEffectiveAtUtc = effectiveAtUtc };
    }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}

/// <summary>
/// جذر لقطة صلاحيات الفرع؛ يتحقق من بصمة البيانات ويمتلك سجلات الموظفين والأجهزة والأذونات.
/// </summary>
public sealed class BranchAccessSnapshot : AggregateRoot
{
    public static readonly TimeSpan MaximumOfflineValidity = TimeSpan.FromHours(24);
    private readonly List<BranchAccessSnapshotEmployee> _employees = [];
    private readonly List<BranchAccessSnapshotPermission> _permissions = [];
    private readonly List<BranchAccessSnapshotDevice> _devices = [];
    private BranchAccessSnapshot() { }

    public Guid BranchId { get; private set; }
    /// <summary>The code that starts every invoice number of the branch.</summary>
    public string BranchCode { get; private set; } = string.Empty;
    /// <summary>The time zone that decides the business day of the branch.</summary>
    public string TimeZoneId { get; private set; } = string.Empty;
    public long SourceVersion { get; private set; }
    public DateTime GeneratedAtUtc { get; private set; }
    public DateTime LastCentralVerifiedAtUtc { get; private set; }
    public DateTime AppliedAtUtc { get; private set; }
    public DateTime ValidUntilUtc { get; private set; }
    /// <summary>The SHA-256 hash of the exact payload bytes, in hexadecimal.</summary>
    public string PayloadHash { get; private set; } = string.Empty;
    public DateTime? ActivatedAtUtc { get; private set; }
    public DateTime? DeactivatedAtUtc { get; private set; }
    public bool IsActive { get; private set; }
    public IReadOnlyCollection<BranchAccessSnapshotEmployee> Employees => _employees.AsReadOnly();
    public IReadOnlyCollection<BranchAccessSnapshotPermission> Permissions => _permissions.AsReadOnly();
    public IReadOnlyCollection<BranchAccessSnapshotDevice> Devices => _devices.AsReadOnly();

    public static BranchAccessSnapshot CreateFromCentral(Guid branchId, string branchCode, string timeZoneId, long sourceVersion, DateTime generatedAtUtc,
        DateTime lastCentralVerifiedAtUtc, DateTime appliedAtUtc, DateTime validUntilUtc,
        ReadOnlySpan<byte> exactPayloadBytes, string advertisedSha256)
    {
        if (branchId == Guid.Empty) throw new ArgumentException("Branch identity cannot be empty.", nameof(branchId));
        if (string.IsNullOrWhiteSpace(branchCode) || branchCode.Length > 10) throw new ArgumentException("The branch code is required and cannot exceed 10 characters.", nameof(branchCode));
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _)) throw new ArgumentException("The time zone of the branch is unknown on this server.", nameof(timeZoneId));
        if (sourceVersion <= 0) throw new ArgumentOutOfRangeException(nameof(sourceVersion));
        EnsureUtc(generatedAtUtc, nameof(generatedAtUtc)); EnsureUtc(lastCentralVerifiedAtUtc, nameof(lastCentralVerifiedAtUtc));
        EnsureUtc(appliedAtUtc, nameof(appliedAtUtc)); EnsureUtc(validUntilUtc, nameof(validUntilUtc));
        var actualHash = Convert.ToHexString(SHA256.HashData(exactPayloadBytes));
        if (!string.Equals(actualHash, advertisedSha256, StringComparison.Ordinal))
            throw new ArgumentException("Payload hash does not match the exact received payload bytes.", nameof(advertisedSha256));
        EnsureValidity(lastCentralVerifiedAtUtc, validUntilUtc);
        if (appliedAtUtc < generatedAtUtc || appliedAtUtc < lastCentralVerifiedAtUtc)
            throw new ArgumentOutOfRangeException(nameof(appliedAtUtc));

        return new() { BranchId = branchId, BranchCode = branchCode, TimeZoneId = timeZoneId, SourceVersion = sourceVersion, GeneratedAtUtc = generatedAtUtc,
            LastCentralVerifiedAtUtc = lastCentralVerifiedAtUtc, AppliedAtUtc = appliedAtUtc,
            ValidUntilUtc = validUntilUtc, PayloadHash = actualHash };
    }

    /// <summary>The calendar day in the branch at a UTC time.</summary>
    public DateOnly LocalDateAt(DateTime atUtc)
    {
        EnsureUtc(atUtc, nameof(atUtc));
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(atUtc, TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId)));
    }

    public void AddEmployee(Guid employeeId, string employeeNumber, string displayName, SnapshotEmploymentStatus status, DateTime effectiveAtUtc,
        DateTime? passwordChangedAtUtc)
    {
        EnsureStaging();
        if (_employees.Any(x => x.EmployeeId == employeeId)) throw new InvalidOperationException("Employee is already included in this snapshot.");
        _employees.Add(BranchAccessSnapshotEmployee.Create(Id, employeeId, employeeNumber, displayName, status, effectiveAtUtc, passwordChangedAtUtc));
    }

    public void AddPermission(Guid employeeId, Guid branchId, string permissionCode, SnapshotPermissionEffect effect, DateTime fromUtc, DateTime? toUtc)
    {
        EnsureStaging();
        if (branchId != BranchId) throw new ArgumentException("Permission Branch must match the snapshot Branch.", nameof(branchId));
        if (!_employees.Any(x => x.EmployeeId == employeeId)) throw new InvalidOperationException("Permission employee is not included in this snapshot.");
        if (_permissions.Any(x => x.EmployeeId == employeeId && string.Equals(x.PermissionCode, permissionCode, StringComparison.Ordinal)))
            throw new InvalidOperationException("A snapshot employee can have only one final result per permission.");
        _permissions.Add(BranchAccessSnapshotPermission.Create(Id, employeeId, branchId, permissionCode, effect, fromUtc, toUtc));
    }

    public void AddDevice(Guid deviceId, string deviceCode, SnapshotDeviceType type, SnapshotDeviceStatus status, string? thumbprint, DateTime effectiveAtUtc)
    {
        EnsureStaging();
        if (_devices.Any(x => x.DeviceId == deviceId)) throw new InvalidOperationException("Device is already included in this snapshot.");
        _devices.Add(BranchAccessSnapshotDevice.Create(Id, deviceId, deviceCode, type, status, thumbprint, effectiveAtUtc));
    }

    public void Activate(DateTime atUtc)
    {
        EnsureStaging(); EnsureUtc(atUtc, nameof(atUtc));
        if (atUtc < AppliedAtUtc || atUtc >= ValidUntilUtc) throw new ArgumentOutOfRangeException(nameof(atUtc));
        IsActive = true; ActivatedAtUtc = atUtc;
    }

    public void Deactivate(DateTime atUtc)
    {
        EnsureUtc(atUtc, nameof(atUtc));
        if (!IsActive) throw new InvalidOperationException("Only the active access snapshot can be deactivated.");
        if (atUtc < AppliedAtUtc) throw new ArgumentOutOfRangeException(nameof(atUtc));
        IsActive = false; DeactivatedAtUtc = atUtc;
    }

    /// <summary>
    /// Central confirmed that this version is still current. Only the verification times change; the content of an
    /// activated snapshot never does.
    /// </summary>
    public void ConfirmVerified(DateTime verifiedAtUtc, DateTime validUntilUtc)
    {
        if (!IsActive) throw new InvalidOperationException("Only the active access snapshot can be confirmed.");
        EnsureUtc(verifiedAtUtc, nameof(verifiedAtUtc)); EnsureUtc(validUntilUtc, nameof(validUntilUtc));
        if (verifiedAtUtc < LastCentralVerifiedAtUtc) throw new ArgumentOutOfRangeException(nameof(verifiedAtUtc), "Verification time cannot move backwards.");
        EnsureValidity(verifiedAtUtc, validUntilUtc);
        LastCentralVerifiedAtUtc = verifiedAtUtc; ValidUntilUtc = validUntilUtc;
    }

    public bool Authorizes(Guid employeeId, Guid deviceId, string permissionCode, DateTime atUtc)
    {
        if (employeeId == Guid.Empty || deviceId == Guid.Empty || string.IsNullOrWhiteSpace(permissionCode)) return false;
        EnsureUtc(atUtc, nameof(atUtc));
        if (!IsActive || atUtc < LastCentralVerifiedAtUtc || atUtc >= ValidUntilUtc) return false;
        if (!_employees.Any(x => x.EmployeeId == employeeId && x.EmploymentStatus == SnapshotEmploymentStatus.Active) ||
            !_devices.Any(x => x.DeviceId == deviceId && x.DeviceStatus == SnapshotDeviceStatus.Active)) return false;
        return _permissions.SingleOrDefault(x => x.EmployeeId == employeeId &&
            string.Equals(x.PermissionCode, permissionCode, StringComparison.Ordinal))?.IsGrantedAt(atUtc) == true;
    }

    /// <summary>The permissions that the employee may use now; an absent permission is denied.</summary>
    public IReadOnlyList<string> PermissionsOf(Guid employeeId, DateTime atUtc)
    {
        EnsureUtc(atUtc, nameof(atUtc));
        return [.. _permissions.Where(x => x.EmployeeId == employeeId && x.IsGrantedAt(atUtc)).Select(x => x.PermissionCode).Order(StringComparer.Ordinal)];
    }

    public bool ContainsActiveEmployeeAndDevice(Guid employeeId, Guid deviceId, DateTime atUtc)
    {
        if (employeeId == Guid.Empty || deviceId == Guid.Empty) return false;
        EnsureUtc(atUtc, nameof(atUtc));
        return IsActive && atUtc >= LastCentralVerifiedAtUtc && atUtc < ValidUntilUtc &&
            _employees.Any(x => x.EmployeeId == employeeId && x.EmploymentStatus == SnapshotEmploymentStatus.Active && x.SnapshotEffectiveAtUtc <= atUtc) &&
            _devices.Any(x => x.DeviceId == deviceId && x.DeviceStatus == SnapshotDeviceStatus.Active && x.SnapshotEffectiveAtUtc <= atUtc);
    }

    /// <summary>Only a point of sale can have a cashier shift; the devices must be loaded.</summary>
    public bool IsActivePointOfSale(Guid deviceId)
        => _devices.Any(x => x.DeviceId == deviceId && x is { DeviceType: SnapshotDeviceType.Pos, DeviceStatus: SnapshotDeviceStatus.Active });

    /// <summary>When Central last changed the password of an employee of this snapshot.</summary>
    public DateTime? PasswordChangedAtUtcOf(Guid employeeId)
        => _employees.SingleOrDefault(x => x.EmployeeId == employeeId)?.PasswordChangedAtUtc;

    private static void EnsureValidity(DateTime verifiedAtUtc, DateTime validUntilUtc)
    {
        if (validUntilUtc <= verifiedAtUtc || validUntilUtc > verifiedAtUtc + MaximumOfflineValidity)
            throw new ArgumentOutOfRangeException(nameof(validUntilUtc), "Snapshot validity must end within 24 hours of Central verification.");
    }
    private void EnsureStaging() { if (ActivatedAtUtc.HasValue) throw new InvalidOperationException("An activated access snapshot is immutable."); }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
