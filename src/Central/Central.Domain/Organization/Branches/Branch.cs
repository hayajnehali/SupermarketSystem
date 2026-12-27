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
        Required(branchCode, 10, nameof(branchCode)); LocalizedName(name); Required(timeZoneId, 100, nameof(timeZoneId));
        Optional(phone, 32, nameof(phone)); Optional(email, 254, nameof(email)); Optional(address, 500, nameof(address));
        Identity(createdByUserId, nameof(createdByUserId)); Utc(createdAtUtc, nameof(createdAtUtc));
        return new Branch { BranchCode = branchCode, Name = name, TimeZoneId = timeZoneId, CreatedByUserId = createdByUserId,
            CreatedAtUtc = createdAtUtc, Phone = phone, Email = email, Address = address };
    }
    public void UpdateContact(LocalizedString name, string timeZoneId, string? phone, string? email, string? address)
    {
        EnsureActive(); LocalizedName(name); Required(timeZoneId, 100, nameof(timeZoneId));
        Optional(phone, 32, nameof(phone)); Optional(email, 254, nameof(email)); Optional(address, 500, nameof(address));
        Name = name; TimeZoneId = timeZoneId; Phone = phone; Email = email; Address = address;
    }
    public void Suspend() { EnsureActive(); Status = BranchStatus.Suspended; }
    public void Reactivate()
    {
        if (Status != BranchStatus.Suspended) throw new InvalidOperationException("Only a suspended branch can be reactivated.");
        Status = BranchStatus.Active;
    }
    private void EnsureActive() { if (Status != BranchStatus.Active) throw new InvalidOperationException("A suspended branch cannot accept operational changes."); }
    private static void Required(string value, int max, string name) { ArgumentException.ThrowIfNullOrWhiteSpace(value); if (value.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void LocalizedName(LocalizedString name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (name.Arabic.Length > 150 || name.English.Length > 150)
            throw new InvalidInputException(ValidationMessageKeys.TextTooLong, "Each branch name language value cannot exceed 150 characters.", nameof(name), 150);
    }
    private static void Optional(string? value, int max, string name) { if (value?.Length > max) throw new ArgumentOutOfRangeException(name); }
    private static void Identity(Guid value, string name) { if (value == Guid.Empty) throw new ArgumentException("Identity cannot be empty.", name); }
    private static void Utc(DateTime value, string name) { if (value.Kind != DateTimeKind.Utc) throw new ArgumentException("Timestamp must be UTC.", name); }
}
