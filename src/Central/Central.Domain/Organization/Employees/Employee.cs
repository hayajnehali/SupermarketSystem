using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;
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
        if (permissionId == Guid.Empty || actorId == Guid.Empty) throw new InvalidInputException(ValidationMessageKeys.Required, "Permission and actor identities are required.");
        if (!Enum.IsDefined(effect)) throw new ArgumentOutOfRangeException(nameof(effect));
        if (string.IsNullOrWhiteSpace(reason)) throw new InvalidInputException(ValidationMessageKeys.Required, "The reason is required.", nameof(reason));
        if (reason.Length > 500) throw new InvalidInputException(ValidationMessageKeys.TooLong, "The reason cannot exceed 500 characters.", nameof(reason), 500);
        EnsureUtc(effectiveFromUtc, nameof(effectiveFromUtc)); EnsureUtc(createdAtUtc, nameof(createdAtUtc));
        return new() { EmployeeId = employeeId, PermissionId = permissionId, Effect = effect, EffectiveFromUtc = effectiveFromUtc,
            Reason = reason, GrantedByUserId = actorId, CreatedAtUtc = createdAtUtc };
    }

    internal bool IsOpen => EffectiveToUtc is null;

    internal void End(DateTime effectiveToUtc)
    {
        EnsureUtc(effectiveToUtc, nameof(effectiveToUtc));
        if (!IsOpen) throw new RuleViolationException("Employee.DecisionEnded", "Permission grant history row is already ended.");
        if (effectiveToUtc <= EffectiveFromUtc) throw new InvalidInputException(ValidationMessageKeys.EndBeforeStart, "End must be later than start.", nameof(effectiveToUtc));
        EffectiveToUtc = effectiveToUtc;
    }

    /// <summary>Stops the decision at this time, whatever its start or planned end.</summary>
    internal void StopAt(DateTime atUtc) => EffectiveToUtc = EffectivePeriod.CalculateEndWhenStoppedAt(EffectiveFromUtc, EffectiveToUtc, atUtc);

    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new InvalidInputException(ValidationMessageKeys.NotUtc, "Timestamp must be UTC.", name); }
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
        if (branchId == Guid.Empty || actorId == Guid.Empty) throw new InvalidInputException(ValidationMessageKeys.Required, "Branch and actor identities are required.");
        EnsureUtc(fromUtc, nameof(fromUtc)); if (reason?.Length > 500) throw new InvalidInputException(ValidationMessageKeys.TooLong, "The reason cannot exceed 500 characters.", nameof(reason), 500);
        return new EmployeeBranchAssignment { EmployeeId = employeeId, BranchId = branchId, EffectiveFromUtc = fromUtc, AssignedByUserId = actorId, Reason = reason };
    }

    /// <summary>True when the period still runs at this time or later.</summary>
    internal bool HasNotEndedBy(DateTime atUtc) => EffectiveToUtc is null || EffectiveToUtc > atUtc;

    internal void End(DateTime toUtc)
    {
        EnsureUtc(toUtc, nameof(toUtc));
        if (EffectiveToUtc.HasValue) throw new RuleViolationException("Employee.AssignmentEnded", "Assignment is already ended.");
        if (toUtc <= EffectiveFromUtc) throw new InvalidInputException(ValidationMessageKeys.EndBeforeStart, "End must be later than start.", nameof(toUtc));
        EffectiveToUtc = toUtc;
    }

    /// <summary>Stops the assignment at this time, whatever its start or planned end.</summary>
    internal void StopAt(DateTime atUtc) => EffectiveToUtc = EffectivePeriod.CalculateEndWhenStoppedAt(EffectiveFromUtc, EffectiveToUtc, atUtc);
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new InvalidInputException(ValidationMessageKeys.NotUtc, "Timestamp must be UTC.", name); }
}

/// <summary>
/// حساب نهاية الفترة المؤرخة عند إيقافها قبل موعدها.
/// </summary>
internal static class EffectivePeriod
{
    // A period that has not started yet cannot end before its start, so it is kept for history with no real length.
    public static DateTime CalculateEndWhenStoppedAt(DateTime fromUtc, DateTime? toUtc, DateTime atUtc)
    {
        var end = atUtc > fromUtc ? atUtc : fromUtc.AddTicks(1);
        return toUtc < end ? toUtc.Value : end;
    }
}

/// <summary>
/// جذر تجميع الموظف؛ يفصل ملف العمل عن بيانات الدخول، ويدير تعيينات الفروع وقرارات الصلاحيات المؤرخة وحالة الموظف.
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
        EnsureIdentity(userId, nameof(userId));
        EnsureRequiredText(employeeNumber, 30, nameof(employeeNumber));
        if (employeeNumber != employeeNumber.Trim())
            throw new InvalidInputException(ValidationMessageKeys.SurroundingWhitespace, "Employee number cannot contain leading or trailing whitespace.", nameof(employeeNumber));
        EnsureRequiredText(fullName, 200, nameof(fullName));
        EnsureMaxLength(phone, 32, nameof(phone));
        EnsureMaxLength(email, 254, nameof(email));
        return new Employee { UserId = userId, EmployeeNumber = employeeNumber, FullName = fullName, HireDate = hireDate, Phone = phone, Email = email };
    }

    public void UpdateProfile(string fullName, string? phone, string? email)
    {
        EnsureNotEnded();
        EnsureRequiredText(fullName, 200, nameof(fullName));
        EnsureMaxLength(phone, 32, nameof(phone));
        EnsureMaxLength(email, 254, nameof(email));
        FullName = fullName;
        Phone = phone;
        Email = email;
    }

    public void AssignToBranch(Guid branchId, DateTime fromUtc, Guid actorId, DateTime changedAtUtc, string? reason = null)
    {
        EnsureActive();
        // A new assignment has no end, so any assignment to the branch that runs after its start overlaps it.
        if (_assignments.Any(x => x.BranchId == branchId && x.HasNotEndedBy(fromUtc)))
            throw new RuleViolationException("Employee.AssignmentOverlap", "The employee already has an assignment to this branch in the period.");
        _assignments.Add(EmployeeBranchAssignment.Create(Id, branchId, fromUtc, actorId, reason));
        MarkUpdated(changedAtUtc);
    }

    public void EndBranchAssignment(Guid assignmentId, DateTime toUtc, DateTime changedAtUtc)
    {
        EnsureNotEnded();
        RequireAssignment(assignmentId).End(toUtc);
        MarkUpdated(changedAtUtc);
    }

    /// <summary>Ends one assignment and starts another branch at the same time (BRS-ORG-013).</summary>
    public void TransferToBranch(Guid assignmentId, Guid newBranchId, DateTime atUtc, Guid actorId, DateTime changedAtUtc, string? reason = null)
    {
        EnsureActive();
        var current = RequireAssignment(assignmentId);
        if (current.BranchId == newBranchId)
            throw new RuleViolationException("Employee.SameBranch", "The employee is already assigned to this branch.");
        current.End(atUtc);
        AssignToBranch(newBranchId, atUtc, actorId, changedAtUtc, reason);
    }

    /// <summary>Records a decision that applies from now on and replaces the open decision about the same permission.</summary>
    public void DecidePermission(Guid permissionId, EmployeePermissionGrantEffect effect, string reason, Guid actorId, DateTime decidedAtUtc)
    {
        EnsureNotEnded();
        var decision = EmployeePermissionGrant.Create(Id, permissionId, effect, decidedAtUtc, reason, actorId, decidedAtUtc);
        foreach (var open in _permissionGrants.Where(x => x.IsOpen && x.PermissionId == permissionId))
            open.StopAt(decidedAtUtc);
        _permissionGrants.Add(decision);
        MarkUpdated(decidedAtUtc);
    }

    public void EndPermissionDecision(Guid decisionId, DateTime endedAtUtc)
    {
        EnsureNotEnded();
        (_permissionGrants.SingleOrDefault(x => x.Id == decisionId)
            ?? throw new RuleViolationException("Employee.DecisionNotFound", "Permission decision does not belong to this employee.")).End(endedAtUtc);
        MarkUpdated(endedAtUtc);
    }

    /// <summary>A central administrator holds every permission of the role, so withdrawals end with the new role.</summary>
    public void BecomeCentralAdministrator(DateTime changedAtUtc)
    {
        RecordAccountChange(changedAtUtc);
        foreach (var withdrawal in _permissionGrants.Where(x => x.IsOpen && x.Effect == EmployeePermissionGrantEffect.Revoke))
            withdrawal.StopAt(changedAtUtc);
    }

    /// <summary>Allows a change of the role or password, and makes it conflict with a parallel change of the employee.</summary>
    public void RecordAccountChange(DateTime changedAtUtc)
    {
        EnsureNotEnded();
        MarkUpdated(changedAtUtc);
    }

    public void Suspend()
    {
        EnsureActive();
        Status = EmployeeStatus.Suspended;
    }

    public void Reactivate()
    {
        EnsureNotEnded();
        if (Status != EmployeeStatus.Suspended)
            throw new RuleViolationException("Employee.NotSuspended", "Only a suspended employee can be reactivated.");
        Status = EmployeeStatus.Active;
    }

    public void EndEmployment(DateOnly endDate, DateTime endedAtUtc)
    {
        EnsureNotEnded();
        EnsureUtc(endedAtUtc, nameof(endedAtUtc));
        if (HireDate.HasValue && endDate < HireDate.Value)
            throw new InvalidInputException("Employee.EndBeforeHire", "End date cannot precede hire date.", nameof(endDate));
        // The date is entered in local time, which is at most 14 hours ahead of UTC.
        if (endDate > DateOnly.FromDateTime(endedAtUtc.AddHours(14)))
            throw new InvalidInputException("Employee.EndDateInFuture", "End date cannot be in the future.", nameof(endDate));

        EndDate = endDate;
        Status = EmployeeStatus.Ended;
        foreach (var assignment in _assignments.Where(x => x.HasNotEndedBy(endedAtUtc)))
            assignment.StopAt(endedAtUtc);
        foreach (var decision in _permissionGrants.Where(x => x.IsOpen))
            decision.StopAt(endedAtUtc);
    }

    // Child rows have their own version, so changing the employee row is what makes two parallel changes conflict.
    private void MarkUpdated(DateTime atUtc)
    {
        EnsureUtc(atUtc, nameof(atUtc));
        UpdatedAtUtc = atUtc;
    }

    private EmployeeBranchAssignment RequireAssignment(Guid assignmentId)
        => _assignments.SingleOrDefault(x => x.Id == assignmentId)
            ?? throw new RuleViolationException("Employee.AssignmentNotFound", "Assignment does not belong to this employee.");

    private void EnsureActive()
    {
        EnsureNotEnded();
        if (Status != EmployeeStatus.Active)
            throw new RuleViolationException("Employee.NotActive", "This operation needs an active employee.");
    }

    private void EnsureNotEnded()
    {
        if (Status == EmployeeStatus.Ended)
            throw new RuleViolationException("Employee.Ended", "An ended employee cannot be modified.");
    }

    private static void EnsureIdentity(Guid value, string name) { if (value == Guid.Empty) throw new InvalidInputException(ValidationMessageKeys.Required, "Identity cannot be empty.", name); }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new InvalidInputException(ValidationMessageKeys.NotUtc, "Timestamp must be UTC.", name); }

    private static void EnsureRequiredText(string value, int max, string name)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidInputException(ValidationMessageKeys.Required, "The value is required.", name);
        EnsureMaxLength(value, max, name);
    }

    private static void EnsureMaxLength(string? value, int max, string name)
    {
        if (value?.Length > max) throw new InvalidInputException(ValidationMessageKeys.TooLong, $"The value cannot exceed {max} characters.", name, max);
    }
}
