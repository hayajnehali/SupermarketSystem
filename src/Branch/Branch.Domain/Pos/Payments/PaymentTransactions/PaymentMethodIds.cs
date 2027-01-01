namespace Branch.Domain.Pos.Payments.PaymentTransactions;

/// <summary>
/// هويات طرق الدفع الثابتة في كل الفروع؛ النقد فقط الآن، لأن قائمة الطرق الإلكترونية يحددها المركز في مرحلتها.
/// </summary>
public static class PaymentMethodIds
{
    /// <summary>Stored with every cash payment, so it must never change.</summary>
    public static readonly Guid Cash = new("6f1c2a54-7d0e-4b5b-9a43-2f8f0c6d1e01");
}
