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

    [Fact]
    public void Supplier_ProductTermsValidateEnvelopeAndPreventOverlappingActivePeriods()
    {
        var supplier = Supplier.Create("SUP-1", "Supplier");
        var productId = Guid.NewGuid();
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        const string validPayload = "{\"schemaVersion\":1,\"terms\":{\"leadDays\":5}}";

        Assert.Throws<ArgumentException>(() => supplier.AddProductTerms(productId, start, termsPayload: "{}"));
        supplier.AddProductTerms(productId, start, start.AddMonths(1), validPayload);
        Assert.Throws<InvalidOperationException>(() => supplier.AddProductTerms(productId, start.AddDays(2), termsPayload: validPayload));
        supplier.AddProductTerms(productId, start.AddMonths(1), termsPayload: validPayload);
        Assert.Equal(2, supplier.ProductTerms.Count);
    }

    [Fact]
    public void Supplier_ProductPricesAreDirectedByProductAndUnitAndKeepSupplierQuoteSeparate()
    {
        var supplier = Supplier.Create("SUP-1", "Supplier");
        var productId = Guid.NewGuid(); var unitId = Guid.NewGuid();
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        supplier.AddProductPrice(productId, unitId, 1.125m, start, start.AddMonths(1));
        Assert.Throws<InvalidOperationException>(() => supplier.AddProductPrice(productId, unitId, 1.250m, start.AddDays(1)));
        supplier.AddProductPrice(productId, Guid.NewGuid(), 0m, start);

        Assert.Equal("JOD", supplier.ProductPrices.First().CurrencyCode);
        Assert.Equal(2, supplier.ProductPrices.Count);
    }

    [Fact]
    public void Supplier_ProductIdentifiersPreserveSubmittedTextAndRequireAtLeastOneValue()
    {
        var supplier = Supplier.Create("SUP-1", "Supplier");
        Assert.Throws<ArgumentException>(() => supplier.AddProductIdentifier(Guid.NewGuid(), null, " ", null));

        supplier.AddProductIdentifier(Guid.NewGuid(), null, "  Vendor-01 ", " 000123 ");

        var identifier = Assert.Single(supplier.ProductIdentifiers);
        Assert.Equal("  Vendor-01 ", identifier.SupplierProductCode);
        Assert.Equal(" 000123 ", identifier.SupplierBarcode);
    }

    [Fact]
    public void Supplier_ReturnTermsPreserveVersionsAndRejectUnknownOrDuplicateReasonCodes()
    {
        var supplier = Supplier.Create("SUP-1", "Supplier");
        var at = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        const string valid = "{\"schemaVersion\":1,\"acceptedReasonCodes\":[1,7]}";

        Assert.Throws<ArgumentException>(() => supplier.AddReturnTerms(1, "{\"schemaVersion\":1,\"acceptedReasonCodes\":[7,7]}",
            null, null, null, null, null, null, at, null, at, Guid.NewGuid()));
        supplier.AddReturnTerms(1, valid, 30, "sealed", null, null, SupplierReturnTransportCostResponsibility.Supplier,
            SupplierReturnCompensationMethod.Refund, at, null, at, Guid.NewGuid());
        Assert.Throws<InvalidOperationException>(() => supplier.AddReturnTerms(1, valid, null, null, null, null, null, null,
            at, null, at, Guid.NewGuid()));
        Assert.Equal(1, Assert.Single(supplier.ReturnTerms).Version);
    }
}
