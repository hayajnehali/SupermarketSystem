using Supermarket.Domain.Shared.Entities;
namespace Central.Domain.Organization.Employees;

public enum EmployeeStatus : byte { Active = 1, Suspended = 2, Ended = 3 }
/// <summary>
/// أثر قرار منح الصلاحية أو سحبها.
/// </summary>
public enum EmployeePermissionGrantEffect : byte { Grant = 1, Revoke = 2 }

/// <summary>
/// قرار منح أو سحب صلاحية مملوك لسجل الموظف.
/// </summary>
public sealed class EmployeePermissionGrant : EntityBase
{
    private EmployeePermissionGrant() { }
    public Guid EmployeeId { get; private set; }
    public Guid PermissionId { get; private set; }
    public EmployeePermissionGrantEffect Effect { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid GrantedByUserId { get; private set; }

    internal static EmployeePermissionGrant Create(Guid employeeId, Guid permissionId, EmployeePermissionGrantEffect effect,
        DateTime effectiveFromUtc, string reason, Guid actorId, DateTime createdAtUtc)
    {
        if (permissionId == Guid.Empty || actorId == Guid.Empty) throw new ArgumentException("Permission and actor identities are required.");
        if (!Enum.IsDefined(effect)) throw new ArgumentOutOfRangeException(nameof(effect));
        ArgumentException.ThrowIfNullOrWhiteSpace(reason); if (reason.Length > 500) throw new ArgumentOutOfRangeException(nameof(reason));
        Utc(effectiveFromUtc, nameof(effectiveFromUtc)); Utc(createdAtUtc, nameof(createdAtUtc));
        return new() { EmployeeId = employeeId, PermissionId = permissionId, Effect = effect, EffectiveFromUtc = effectiveFromUtc,
            Reason = reason, GrantedByUserId = actorId, CreatedAtUtc = createdAtUtc };
    }

    internal void End(DateTime effectiveToUtc)
    {
        Utc(effectiveToUtc, nameof(effectiveToUtc));
        if (EffectiveToUtc.HasValue) throw new InvalidOperationException("Permission grant history row is already ended.");
        if (effectiveToUtc <= EffectiveFromUtc) throw new ArgumentOutOfRangeException(nameof(effectiveToUtc));
        EffectiveToUtc = effectiveToUtc;
    }

    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}

/// <summary>
/// تعيين فرع مؤرخ تابع للموظف؛ يسمح بالتعيين المتزامن في عدة فروع.
/// </summary>
public sealed class EmployeeBranchAssignment : EntityBase
{
    private EmployeeBranchAssignment() { }
    public Guid EmployeeId { get; private set; }
    public Guid BranchId { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public Guid AssignedByUserId { get; private set; }
    public string? Reason { get; private set; }
    internal static EmployeeBranchAssignment Create(Guid employeeId, Guid branchId, DateTime fromUtc, Guid actorId, string? reason)
    {
        if (branchId == Guid.Empty || actorId == Guid.Empty) throw new ArgumentException("Branch and actor identities are required.");
        Utc(fromUtc, nameof(fromUtc)); if (reason?.Length > 500) throw new ArgumentOutOfRangeException(nameof(reason));
        return new EmployeeBranchAssignment { EmployeeId = employeeId, BranchId = branchId, EffectiveFromUtc = fromUtc, AssignedByUserId = actorId, Reason = reason };
    }
    internal void End(DateTime toUtc)
    {
        Utc(toUtc, nameof(toUtc)); if (EffectiveToUtc.HasValue) throw new InvalidOperationException("Assignment is already ended.");
        if (toUtc <= EffectiveFromUtc) throw new ArgumentOutOfRangeException(nameof(toUtc), "End must be later than start.");
        EffectiveToUtc = toUtc;
    }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}

/// <summary>
/// جذر تجميع الموظف؛ يفصل ملف العمل عن بيانات الدخول ويدير التعيينات المؤرخة.
/// </summary>
public sealed class Employee : AggregateRoot
{
    private readonly List<EmployeeBranchAssignment> _assignments = [];
    private readonly List<EmployeePermissionGrant> _permissionGrants = [];
    private Employee() { }
    public Guid UserId { get; private set; }
    public string EmployeeNumber { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public EmployeeStatus Status { get; private set; } = EmployeeStatus.Active;
    public DateOnly? HireDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public IReadOnlyCollection<EmployeeBranchAssignment> Assignments => _assignments.AsReadOnly();
    public IReadOnlyCollection<EmployeePermissionGrant> PermissionGrants => _permissionGrants.AsReadOnly();

    public static Employee Create(Guid userId, string employeeNumber, string fullName, DateOnly? hireDate = null, string? phone = null, string? email = null)
    {
        Identity(userId, nameof(userId)); Required(employeeNumber, 30, nameof(employeeNumber)); Required(fullName, 200, nameof(fullName));
        Optional(phone, 32, nameof(phone)); Optional(email, 254, nameof(email));
        return new Employee { UserId = userId, EmployeeNumber = employeeNumber, FullName = fullName, HireDate = hireDate, Phone = phone, Email = email };
    }
    public void UpdateProfile(string fullName, string? phone, string? email)
    {
        EnsureNotEnded(); Required(fullName, 200, nameof(fullName)); Optional(phone, 32, nameof(phone)); Optional(email, 254, nameof(email));
        FullName = fullName; Phone = phone; Email = email;
    }
    public void AssignToBranch(Guid branchId, DateTime fromUtc, Guid actorId, string? reason = null)
    {
        EnsureActive();
        if (_assignments.Any(x => x.BranchId == branchId && x.EffectiveFromUtc == fromUtc)) throw new InvalidOperationException("Duplicate employee/branch assignment start.");
        _assignments.Add(EmployeeBranchAssignment.Create(Id, branchId, fromUtc, actorId, reason));
    }
    public void EndBranchAssignment(Guid assignmentId, DateTime toUtc)
    {
        EnsureNotEnded(); if (assignmentId == Guid.Empty) throw new ArgumentException("Assignment identity cannot be empty.", nameof(assignmentId));
        (_assignments.SingleOrDefault(x => x.Id == assignmentId) ?? throw new InvalidOperationException("Assignment does not belong to this employee.")).End(toUtc);
    }
    public void RecordPermissionGrant(Guid permissionId, EmployeePermissionGrantEffect effect, DateTime effectiveFromUtc,
        string reason, Guid actorId, DateTime createdAtUtc)
    {
        EnsureNotEnded();
        _permissionGrants.Add(EmployeePermissionGrant.Create(Id, permissionId, effect, effectiveFromUtc, reason, actorId, createdAtUtc));
    }
    public void EndPermissionGrant(Guid grantId, DateTime effectiveToUtc)
    {
        EnsureNotEnded(); if (grantId == Guid.Empty) throw new ArgumentException("Grant identity cannot be empty.", nameof(grantId));
        (_permissionGrants.SingleOrDefault(x => x.Id == grantId) ?? throw new InvalidOperationException("Permission decision does not belong to this employee.")).End(effectiveToUtc);
    }
    public void Suspend() { EnsureActive(); Status = EmployeeStatus.Suspended; }
    public void Reactivate() { if (Status != EmployeeStatus.Suspended) throw new InvalidOperationException("Only a suspended employee can be reactivated."); Status = EmployeeStatus.Active; }
    public void EndEmployment(DateOnly endDate)
    {
        EnsureNotEnded(); if (HireDate.HasValue && endDate < HireDate.Value) throw new ArgumentOutOfRangeException(nameof(endDate), "End date cannot precede hire date.");
        EndDate = endDate; Status = EmployeeStatus.Ended;
    }
    private void EnsureActive() { if (Status != EmployeeStatus.Active) throw new InvalidOperationException("Only an active employee can receive new branch assignments."); }
    private void EnsureNotEnded() { if (Status == EmployeeStatus.Ended) throw new InvalidOperationException("An ended employee cannot be modified."); }
    private static void Identity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void Required(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void Optional(string? value, int max, string name) { if (value?.Length > max) throw new ArgumentOutOfRangeException(name); }
}
