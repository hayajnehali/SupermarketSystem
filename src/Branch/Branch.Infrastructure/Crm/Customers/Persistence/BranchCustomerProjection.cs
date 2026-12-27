namespace Branch.Infrastructure.Crm.Customers.Persistence;

/// <summary>
/// يسجّل الحد الأدنى من بيانات العميل المنسوخة من المركز لاستخدامها في تنفيذ الطلبات المعيّنة للفرع.
/// </summary>
public sealed class BranchCustomerProjection
{
    private BranchCustomerProjection()
    {
    }

    public Guid CustomerId { get; private set; }
    public Guid UserId { get; private set; }
    public string CustomerNumber { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string NormalizedPhone { get; private set; } = string.Empty;
    public DateTime? PhoneVerifiedAtUtc { get; private set; }
    public string? Email { get; private set; }
    public byte CustomerStatus { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
}
