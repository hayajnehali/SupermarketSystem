namespace Supermarket.Contracts.Integration.BranchAccess;

/// <summary>
/// من يستطيع العمل في الفرع وبأي أجهزة وصلاحيات؛ الغائب عن المحتوى مرفوض (TD-41).
/// </summary>
/// <param name="BranchCode">Every invoice number of the branch starts with it.</param>
/// <param name="TimeZoneId">The branch counts its own business days, for example for expiry dates.</param>
public sealed record BranchAccessContent(
    int SchemaVersion,
    Guid BranchId,
    string BranchCode,
    string TimeZoneId,
    IReadOnlyList<BranchAccessEmployee> Employees,
    IReadOnlyList<BranchAccessPermission> Permissions,
    IReadOnlyList<BranchAccessDevice> Devices);

/// <summary>An active employee with a current assignment to the branch, and when the password last changed.</summary>
public sealed record BranchAccessEmployee(
    Guid EmployeeId, string EmployeeNumber, string FullName, DateTime EffectiveAtUtc, DateTime? PasswordChangedAtUtc);

/// <summary>A permission that the employee holds; it ends with the assignment.</summary>
public sealed record BranchAccessPermission(
    Guid EmployeeId, string PermissionCode, DateTime EffectiveFromUtc, DateTime? EffectiveToUtc);

/// <summary>An active device; the thumbprint is the hash of its credential.</summary>
public sealed record BranchAccessDevice(
    Guid DeviceId, string DeviceCode, byte DeviceType, string CredentialThumbprint, DateTime EffectiveAtUtc);
