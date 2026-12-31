using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;
using Supermarket.Domain.Shared.ValueObjects;
namespace Central.Domain.Organization.Branches;

/// <summary>
/// حالة الفرع المركزية؛ الأرقام ثابتة في العقد الفيزيائي.
/// </summary>
public enum BranchStatus : byte { Active = 1, Suspended = 2 }

/// <summary>
/// جذر تجميع الفرع؛ يحفظ بياناته ويوقف العمليات دون حذف التاريخ.
/// </summary>
public sealed class Branch : AggregateRoot
{
    private Branch() { }
    public string BranchCode { get; private set; } = string.Empty;
    public LocalizedString Name { get; private set; } = null!;
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public string? Address { get; private set; }
    public string TimeZoneId { get; private set; } = string.Empty;
    public BranchStatus Status { get; private set; } = BranchStatus.Active;

    public static Branch Create(string branchCode, LocalizedString name, string timeZoneId, Guid createdByUserId, DateTime createdAtUtc, string? phone = null, string? email = null, string? address = null)
    {
        EnsureRequiredText(branchCode, 10, nameof(branchCode));
        if (branchCode != branchCode.Trim())
            throw new InvalidInputException(ValidationMessageKeys.SurroundingWhitespace, "Branch code cannot contain leading or trailing whitespace.", nameof(branchCode));
        EnsureNameLength(name); EnsureRequiredText(timeZoneId, 100, nameof(timeZoneId));
        EnsureMaxLength(phone, 32, nameof(phone)); EnsureMaxLength(email, 254, nameof(email)); EnsureMaxLength(address, 500, nameof(address));
        EnsureIdentity(createdByUserId, nameof(createdByUserId)); EnsureUtc(createdAtUtc, nameof(createdAtUtc));
        return new Branch { BranchCode = branchCode, Name = name, TimeZoneId = timeZoneId, CreatedByUserId = createdByUserId,
            CreatedAtUtc = createdAtUtc, Phone = phone, Email = email, Address = address };
    }
    public void UpdateContact(LocalizedString name, string timeZoneId, string? phone, string? email, string? address)
    {
        EnsureActive(); EnsureNameLength(name); EnsureRequiredText(timeZoneId, 100, nameof(timeZoneId));
        EnsureMaxLength(phone, 32, nameof(phone)); EnsureMaxLength(email, 254, nameof(email)); EnsureMaxLength(address, 500, nameof(address));
        Name = name; TimeZoneId = timeZoneId; Phone = phone; Email = email; Address = address;
    }
    public void Suspend()
    {
        EnsureActive();
        Status = BranchStatus.Suspended;
    }
    public void Reactivate()
    {
        if (Status != BranchStatus.Suspended) throw new RuleViolationException("Branch.NotSuspended", "Only a suspended branch can be reactivated.");
        Status = BranchStatus.Active;
    }
    private void EnsureActive() { if (Status != BranchStatus.Active) throw new RuleViolationException("Branch.Suspended", "A suspended branch cannot accept operational changes."); }
    private static void EnsureRequiredText(string value, int max, string name)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidInputException(ValidationMessageKeys.Required, "The value is required.", name);
        EnsureMaxLength(value, max, name);
    }
    private static void EnsureNameLength(LocalizedString name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (name.Arabic.Length > 150 || name.English.Length > 150)
            throw new InvalidInputException(ValidationMessageKeys.TextTooLong, "Each branch name language value cannot exceed 150 characters.", nameof(name), 150);
    }
    private static void EnsureMaxLength(string? value, int max, string name)
    {
        if (value?.Length > max) throw new InvalidInputException(ValidationMessageKeys.TooLong, $"The value cannot exceed {max} characters.", name, max);
    }
    private static void EnsureIdentity(Guid value, string name) { if (value == Guid.Empty) throw new InvalidInputException(ValidationMessageKeys.Required, "Identity cannot be empty.", name); }
    private static void EnsureUtc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new InvalidInputException(ValidationMessageKeys.NotUtc, "Timestamp must be UTC.", name); }
}
