namespace Branch.Infrastructure.Payments.PaymentMethods.Persistence;

/// <summary>
/// سجل بنية تحتية يمثّل النسخة المعتمدة للقراءة فقط من طرق الدفع المركزية داخل قاعدة الفرع.
/// </summary>
public sealed class BranchPaymentMethodProjection
{
    private BranchPaymentMethodProjection()
    {
    }

    public Guid PaymentMethodId { get; private set; }
    public string PaymentMethodCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public byte MethodType { get; private set; }
    public Guid? PaymentProviderAccountId { get; private set; }
    public byte IntegrationMode { get; private set; }
    public bool IsAllowedOffline { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
}
