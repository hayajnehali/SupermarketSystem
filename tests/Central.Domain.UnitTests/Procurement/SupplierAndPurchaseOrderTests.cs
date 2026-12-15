using Central.Domain.Procurement;
using Xunit;

namespace Central.Domain.UnitTests.Procurement;

/// <summary>
/// اختبارات اعتماد المورد، جهة الاتصال الأساسية وثبات لقطة أمر الشراء.
/// </summary>
public sealed class SupplierAndPurchaseOrderTests
{
    [Fact]
    public void Supplier_RequiresApprovalBeforeSuspension_AndOnePrimaryContact()
    {
        var supplier = Supplier.Create("SUP-1", "Supplier");
        Assert.Throws<InvalidOperationException>(() => supplier.Suspend(Guid.NewGuid(), DateTime.UtcNow, "reason"));
        supplier.AddContact("A", null, null, null, true);
        Assert.Throws<InvalidOperationException>(() => supplier.AddContact("B", null, null, null, true));
        supplier.AddContact("B", null, null, null, false);
        supplier.SetPrimaryContact(supplier.Contacts.Last().Id);
        Assert.Single(supplier.Contacts.Where(x => x.IsActive && x.IsPrimary));
        supplier.Approve(Guid.NewGuid(), DateTime.UtcNow);
        supplier.Suspend(Guid.NewGuid(), DateTime.UtcNow, "Compliance hold");
        Assert.Equal(SupplierStatus.Suspended, supplier.Status);
    }
    [Fact]
    public void PurchaseOrder_RequiresLinesAndApprovedSupplier_ThenLocksLines()
    {
        var order = PurchaseOrder.Create("PO-1", Guid.NewGuid(), null, new DateOnly(2026, 12, 1), null, "JOD", Guid.NewGuid(), DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => order.Approve(Guid.NewGuid(), DateTime.UtcNow, true));
        order.AddLine(Guid.NewGuid(), Guid.NewGuid(), 2m, 1.250m);
        Assert.Throws<InvalidOperationException>(() => order.Approve(Guid.NewGuid(), DateTime.UtcNow, false));
        order.Approve(Guid.NewGuid(), DateTime.UtcNow, true);
        Assert.Throws<InvalidOperationException>(() => order.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, 1m));
        Assert.Equal(2.500m, order.Subtotal);
    }
}
