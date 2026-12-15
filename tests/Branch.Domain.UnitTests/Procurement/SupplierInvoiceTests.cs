using Branch.Domain.Procurement;
using Xunit;

namespace Branch.Domain.UnitTests.Procurement;

/// <summary>
/// اختبارات تسجيل فاتورة المورد وحفظ رقمها الأصلي ومطابقة مجموع البنود.
/// </summary>
public sealed class SupplierInvoiceTests
{
    [Fact]
    public void Register_RequiresLinesAndMatchingSubtotal()
    {
        var now = DateTime.UtcNow;
        var invoice = SupplierInvoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), " INV-01 ", "INV-01",
            new DateOnly(2026, 12, 1), "JOD", 20m, 20m, Guid.NewGuid(), now);
        Assert.Throws<InvalidOperationException>(() => invoice.Register(now));
        invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), 2m, 10m, 20m);
        invoice.Register(now);
        Assert.Equal(" INV-01 ", invoice.SupplierInvoiceNumber);
        Assert.Throws<InvalidOperationException>(() => invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, 1m, 1m));
    }
}
