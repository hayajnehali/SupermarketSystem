using Central.Domain.Procurement;
using Xunit;

namespace Central.Domain.UnitTests.Procurement;

/// <summary>
/// يختبر ثوابت مراجعة طلبات الشراء واستلامها وفواتير الموردين والمدفوعات وتعديلات أوامر الشراء.
/// </summary>
public sealed class PhaseEightProcurementCoverageTests
{
    [Fact]
    public void Purchase_request_review_keeps_decision_history_and_requires_valid_quantities()
    {
        var review = PurchaseRequestReview.Create(Guid.NewGuid()); var line = Guid.NewGuid(); var at = DateTime.UtcNow;
        var decision = review.RecordDecision(PurchaseRequestDecisionKind.Approve, "موافقة", Guid.NewGuid(), at,
            [(line, 4m, PurchaseRequestLineDecisionKind.Adjust, "كمية معتمدة")]);
        Assert.Single(review.Decisions); Assert.Equal(4m, Assert.Single(decision.Lines).ApprovedQuantity);
        Assert.Throws<ArgumentOutOfRangeException>(() => review.RecordDecision(PurchaseRequestDecisionKind.Approve, "موافقة", Guid.NewGuid(), at.AddSeconds(1),
            [(Guid.NewGuid(), 0m, PurchaseRequestLineDecisionKind.Approve, null)]));
    }

    [Fact]
    public void Receipt_rejection_cannot_approve_excess_quantity()
    {
        var review = PurchaseReceiptReview.Create(Guid.NewGuid());
        Assert.Throws<ArgumentException>(() => review.RecordDecision(PurchaseReceiptDecisionType.ExcessQuantity, "رفض الزيادة", Guid.NewGuid(), DateTime.UtcNow,
            [(Guid.NewGuid(), 1m, PurchaseReceiptLineDecisionKind.Reject, null)]));
        Assert.Empty(review.Decisions);
    }

    [Fact]
    public void Supplier_invoice_cannot_be_approved_with_unmatched_lines_or_open_discrepancies()
    {
        var review = SupplierInvoiceReview.Create(Guid.NewGuid(), Guid.NewGuid());
        review.AddMatch(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 5m, 1.25m, SupplierInvoiceMatchStatus.QuantityMismatch);
        review.AddDueDate(new DateOnly(2027, 1, 1), 6.25m);
        Assert.Throws<InvalidOperationException>(review.Approve);
        var matched = SupplierInvoiceReview.Create(Guid.NewGuid(), Guid.NewGuid());
        matched.AddMatch(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 5m, 1.25m, SupplierInvoiceMatchStatus.Matched);
        matched.AddDueDate(new DateOnly(2027, 1, 1), 6.25m);
        matched.AddDiscrepancy(null, SupplierInvoiceDiscrepancyType.Other, "تباين");
        Assert.Throws<InvalidOperationException>(matched.Approve);
    }

    [Fact]
    public void Supplier_payment_requires_same_supplier_exact_total_and_approval_before_execution()
    {
        var supplier = Guid.NewGuid(); var payment = SupplierPayment.Create(supplier, Guid.NewGuid(), "PAY-1", 100m, "JOD", SupplierPaymentMethod.BankTransfer, DateTime.UtcNow);
        Assert.Throws<ArgumentException>(() => payment.AddAllocation(Guid.NewGuid(), Guid.NewGuid(), 100m, 100m));
        payment.AddAllocation(Guid.NewGuid(), supplier, 60m, 60m);
        Assert.Throws<InvalidOperationException>(() => payment.Approve(Guid.NewGuid(), DateTime.UtcNow));
        payment.AddAllocation(Guid.NewGuid(), supplier, 40m, 40m);
        var approved = DateTime.UtcNow; payment.Approve(Guid.NewGuid(), approved); payment.Execute(Guid.NewGuid(), approved.AddSeconds(1));
        Assert.Equal(SupplierPaymentStatus.Executed, payment.Status);
        Assert.Throws<InvalidOperationException>(() => payment.AddAllocation(Guid.NewGuid(), supplier, 1m, 1m));
    }

    [Fact]
    public void Purchase_order_amendment_adds_an_immutable_revision()
    {
        var order = PurchaseOrder.Create("PO-1", Guid.NewGuid(), null, new DateOnly(2026, 1, 1), null, "JOD", Guid.NewGuid(), DateTime.UtcNow);
        order.AddLine(Guid.NewGuid(), Guid.NewGuid(), 2m, 3m); var approved = DateTime.UtcNow.AddSeconds(1); order.Approve(Guid.NewGuid(), approved, supplierIsApproved: true);
        order.AmendApprovedOrder(Guid.NewGuid(), approved.AddSeconds(1), [(Guid.NewGuid(), Guid.NewGuid(), 4m, 5m, (string?)null)]);
        Assert.Equal(2, order.CurrentRevisionNumber); Assert.Equal(new[] { 1, 2 }, order.Revisions.OrderBy(x => x.RevisionNumber).Select(x => x.RevisionNumber));
        Assert.Equal(6m, order.Revisions.First().Subtotal); Assert.Equal(20m, order.Subtotal);
    }
}
