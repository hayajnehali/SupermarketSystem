using Branch.Domain.Pos.Sales;
using Xunit;

namespace Branch.Domain.UnitTests.Pos.Sales;

/// <summary>
/// يختبر تسجيل مرتجعات POS ولقطات البنود الأصلية وحدود الكميات وانتقال السجل إلى الفحص.
/// </summary>
public sealed class SalesReturnTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private static SalesInvoice CreateCompletedInvoice(decimal quantity = 2m, decimal unitPrice = 10m, decimal discount = 2m)
    {
        var invoice = SalesInvoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now, Guid.NewGuid());
        invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU-01", "منتج", "Product",
            "قطعة", "Piece", "PCS", quantity, quantity, 1m, unitPrice, quantity * unitPrice, discount);
        if (discount > 0)
            invoice.AddLineDiscount(invoice.Lines.Single().Id, DiscountSourceType.ProductPromotion,
                Guid.NewGuid(), 1, "Product promotion", discount, Now.AddSeconds(1));

        var paymentAmount = Math.Round(invoice.FinalAmount, 2, MidpointRounding.AwayFromZero);
        var payment = Branch.Domain.Pos.Payments.PaymentTransaction.InitiatePos(
            Guid.NewGuid(), invoice.CashierShiftId, invoice.PosDeviceId, Guid.NewGuid(),
            invoice.Id, paymentAmount, "JOD", Guid.NewGuid(), Now);
        payment.ConfirmByCashier(Guid.NewGuid(), Now.AddMinutes(1));
        invoice.AddConfirmedPaymentAllocation(payment, paymentAmount, Now.AddMinutes(2), Guid.NewGuid());
        invoice.Complete("BR01-2026-000001", 2026, 1, Now.AddMinutes(3));
        return invoice;
    }

    private static SalesReturn CreateReturn(SalesInvoice invoice)
        => SalesReturn.Create("RET-BR01-000001", invoice, Guid.NewGuid(), Now.AddMinutes(4), "Customer changed mind");

    [Fact]
    public void Inspection_and_disposition_must_cover_every_returned_quantity_before_completion()
    {
        var invoice = CreateCompletedInvoice(); var returnRecord = CreateReturn(invoice); var invoiceLine = Assert.Single(invoice.Lines);
        var returnLine = returnRecord.AddLine(invoice, invoiceLine.Id, 1m, 0m); returnRecord.SubmitForInspection();
        var inspection = returnRecord.InspectLine(returnLine.Id, 1m, SalesReturnInspectionOutcome.Sellable, null, Guid.NewGuid(), Now.AddMinutes(5));
        Assert.Throws<InvalidOperationException>(returnRecord.CompleteAfterDisposition);
        returnRecord.RecordDisposition(inspection.Id, SalesReturnDispositionType.ReturnToSellableStock, 1m, Guid.NewGuid(), Now.AddMinutes(6), movementId: Guid.NewGuid());
        returnRecord.CompleteAfterDisposition();
        Assert.Equal(SalesReturnStatus.Completed, returnRecord.Status);
    }

    [Fact]
    public void Invoice_sequence_is_monotonic_and_invoice_issue_cost_is_bounded_by_sold_base_quantity()
    {
        var sequence = InvoiceSequence.Create(2026, Now);
        Assert.Equal(1L, sequence.Allocate(Now.AddSeconds(1)));
        Assert.Equal(2L, sequence.Allocate(Now.AddSeconds(2)));
        var invoice = CreateCompletedInvoice(); var line = Assert.Single(invoice.Lines); var batch = Guid.NewGuid();
        invoice.RecordBatchIssue(line.Id, batch, line.BaseQuantity, 2m);
        Assert.Throws<ArgumentOutOfRangeException>(() => invoice.RecordBatchIssue(line.Id, Guid.NewGuid(), 0.1m, 2m));
        Assert.Equal(line.BaseQuantity * 2m, Assert.Single(invoice.BatchIssues).CostAmount);
    }

    [Fact]
    public void Create_ShouldInitializeReturnAgainstCompletedInvoiceWithoutChangingInvoice()
    {
        var invoice = CreateCompletedInvoice();
        var originalLine = Assert.Single(invoice.Lines);
        var originalQuantity = originalLine.Quantity;
        var originalFinalAmount = invoice.FinalAmount;
        var invoiceNumber = invoice.InvoiceNumber;

        var salesReturn = CreateReturn(invoice);

        Assert.NotEqual(Guid.Empty, salesReturn.Id);
        Assert.Equal("RET-BR01-000001", salesReturn.ReturnReference);
        Assert.Equal(invoice.Id, salesReturn.OriginalSalesInvoiceId);
        Assert.Equal(invoice.CustomerId, salesReturn.CustomerId);
        Assert.Equal(SalesReturnStatus.Requested, salesReturn.Status);
        Assert.Empty(salesReturn.Lines);
        Assert.Equal(originalQuantity, originalLine.Quantity);
        Assert.Equal(originalFinalAmount, invoice.FinalAmount);
        Assert.Equal(invoiceNumber, invoice.InvoiceNumber);
    }

    [Fact]
    public void Create_ShouldRejectInvalidInvoiceReferenceAndMetadata()
    {
        var draft = SalesInvoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, Now, Guid.NewGuid());
        Assert.Throws<InvalidOperationException>(() =>
            SalesReturn.Create("RET-1", draft, Guid.NewGuid(), Now, "Reason"));

        var invoice = CreateCompletedInvoice();
        Assert.Throws<ArgumentException>(() =>
            SalesReturn.Create(" ", invoice, Guid.NewGuid(), Now.AddMinutes(4), "Reason"));
        Assert.Throws<ArgumentException>(() =>
            SalesReturn.Create("RET-1", invoice, Guid.Empty, Now.AddMinutes(4), "Reason"));
        Assert.Throws<ArgumentException>(() =>
            SalesReturn.Create("RET-1", invoice, Guid.NewGuid(), Now.AddMinutes(4), " "));
        Assert.Throws<ArgumentException>(() =>
            SalesReturn.Create("RET-1", invoice, Guid.NewGuid(), Now.AddMinutes(2), "Reason"));
        Assert.Throws<ArgumentException>(() =>
            SalesReturn.Create("RET-1", invoice, Guid.NewGuid(),
                DateTime.SpecifyKind(Now.AddMinutes(4), DateTimeKind.Local), "Reason"));
    }

    [Fact]
    public void AddLine_ShouldSnapshotOriginalPriceDiscountAndEligibleRefundProportionally()
    {
        var invoice = CreateCompletedInvoice(quantity: 4m, unitPrice: 10m, discount: 4m);
        var originalLine = Assert.Single(invoice.Lines);
        var salesReturn = CreateReturn(invoice);

        var line = salesReturn.AddLine(invoice, originalLine.Id, 2m, 0m);

        Assert.Same(line, Assert.Single(salesReturn.Lines));
        Assert.Equal(originalLine.Id, line.OriginalSalesInvoiceLineId);
        Assert.Equal(originalLine.ProductId, line.ProductId);
        Assert.Equal(originalLine.ProductUnitId, line.ProductUnitId);
        Assert.Equal(2m, line.ReturnedQuantity);
        Assert.Equal(10m, line.OriginalUnitPriceSnapshot);
        Assert.Equal(2m, line.OriginalDiscountSnapshot);
        Assert.Equal(18m, line.EligibleRefundAmount);
    }

    [Fact]
    public void AddLine_ShouldAllocateDiscountCumulativelyAcrossPartialReturns()
    {
        var invoice = CreateCompletedInvoice(quantity: 3m, unitPrice: 10m, discount: 1m);
        var originalLine = Assert.Single(invoice.Lines);
        var previousReturnedQuantity = 0m;
        var totalAllocatedDiscount = 0m;
        var totalReturnAmount = 0m;
        var expectedDiscounts = new[] { 0.333m, 0.334m, 0.333m };

        for (var index = 0; index < expectedDiscounts.Length; index++)
        {
            var salesReturn = SalesReturn.Create(
                $"RET-BR01-00000{index + 1}",
                invoice,
                Guid.NewGuid(),
                Now.AddMinutes(4 + index),
                "Partial return");

            var line = salesReturn.AddLine(
                invoice,
                originalLine.Id,
                returnedQuantity: 1m,
                previouslyReturnedQuantity: previousReturnedQuantity);

            Assert.Equal(expectedDiscounts[index], line.OriginalDiscountSnapshot);
            totalAllocatedDiscount += line.OriginalDiscountSnapshot;
            totalReturnAmount += line.EligibleRefundAmount;
            previousReturnedQuantity += 1m;
        }

        Assert.Equal(originalLine.DiscountAmount, totalAllocatedDiscount);
        Assert.Equal(originalLine.NetLineAmount, totalReturnAmount);
        Assert.Equal(3m, previousReturnedQuantity);
    }

    [Fact]
    public void AddLine_ShouldIncludeSavedBasketDiscountAllocationsAcrossPartialReturns()
    {
        var invoice = SalesInvoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, Now, Guid.NewGuid());
        invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU-BASKET", "منتج", "Product",
            "قطعة", "Piece", "PCS", 4m, 4m, 1m, 10m, 40m, 4m);
        var originalLine = Assert.Single(invoice.Lines);
        invoice.AddLineDiscount(originalLine.Id, DiscountSourceType.ProductPromotion,
            Guid.NewGuid(), 1, "Product promotion", 4m, Now.AddSeconds(1));
        invoice.AddBasketDiscount(
            DiscountSourceType.BasketPromotion,
            Guid.NewGuid(),
            1,
            "Basket promotion",
            2m,
            Now.AddMinutes(1),
            new[] { originalLine.Id });

        var payableAmount = Math.Round(invoice.FinalAmount, 2, MidpointRounding.AwayFromZero);
        var payment = Branch.Domain.Pos.Payments.PaymentTransaction.InitiatePos(
            Guid.NewGuid(), invoice.CashierShiftId, invoice.PosDeviceId, Guid.NewGuid(),
            invoice.Id, payableAmount, "JOD", Guid.NewGuid(), Now);
        payment.ConfirmByCashier(Guid.NewGuid(), Now.AddMinutes(2));
        invoice.AddConfirmedPaymentAllocation(payment, payableAmount, Now.AddMinutes(2), Guid.NewGuid());
        invoice.Complete("BR01-2026-000099", 2026, 99, Now.AddMinutes(3));

        var firstReturn = SalesReturn.Create("RET-BR01-000099-A", invoice, Guid.NewGuid(), Now.AddMinutes(4), "Partial return");
        var secondReturn = SalesReturn.Create("RET-BR01-000099-B", invoice, Guid.NewGuid(), Now.AddMinutes(5), "Partial return");

        var firstLine = firstReturn.AddLine(invoice, originalLine.Id, 2m, 0m);
        var secondLine = secondReturn.AddLine(invoice, originalLine.Id, 2m, 2m);

        Assert.Equal(3m, firstLine.OriginalDiscountSnapshot);
        Assert.Equal(3m, secondLine.OriginalDiscountSnapshot);
        Assert.Equal(17m, firstLine.EligibleRefundAmount);
        Assert.Equal(17m, secondLine.EligibleRefundAmount);
        Assert.Equal(invoice.DiscountAmount, firstLine.OriginalDiscountSnapshot + secondLine.OriginalDiscountSnapshot);
        Assert.Equal(invoice.FinalAmount, firstLine.EligibleRefundAmount + secondLine.EligibleRefundAmount);
    }


    private static void CompleteInvoice(SalesInvoice invoice, string invoiceNumber, long sequenceNumber)
    {
        var paymentAmount = Math.Round(invoice.FinalAmount, 2, MidpointRounding.AwayFromZero);
        var payment = Branch.Domain.Pos.Payments.PaymentTransaction.InitiatePos(
            Guid.NewGuid(), invoice.CashierShiftId, invoice.PosDeviceId, Guid.NewGuid(),
            invoice.Id, paymentAmount, "JOD", Guid.NewGuid(), Now);
        payment.ConfirmByCashier(Guid.NewGuid(), Now.AddMinutes(1));
        invoice.AddConfirmedPaymentAllocation(payment, paymentAmount, Now.AddMinutes(2), Guid.NewGuid());
        invoice.Complete(invoiceNumber, 2026, sequenceNumber, Now.AddMinutes(3));
    }

    [Fact]
    public void AddLine_ShouldUseEverySavedBasketDiscountAllocationForPartialReturns()
    {
        var invoice = SalesInvoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, Now, Guid.NewGuid());
        invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU-MULTI", "منتج", "Product",
            "قطعة", "Piece", "PCS", 4m, 4m, 1m, 10m, 40m, 4m);
        var originalLine = Assert.Single(invoice.Lines);
        invoice.AddLineDiscount(originalLine.Id, DiscountSourceType.ProductPromotion,
            Guid.NewGuid(), 1, "Product promotion", 4m, Now.AddSeconds(1));

        invoice.AddBasketDiscount(
            DiscountSourceType.BasketPromotion, Guid.NewGuid(), 1, "First basket promotion",
            2m, Now.AddMinutes(1), new[] { originalLine.Id });
        invoice.AddBasketDiscount(
            DiscountSourceType.BasketPromotion, Guid.NewGuid(), 2, "Second basket promotion",
            2m, Now.AddMinutes(2), new[] { originalLine.Id });

        Assert.Equal(2, invoice.DiscountLineAllocations.Count);
        Assert.All(invoice.DiscountLineAllocations, allocation =>
        {
            Assert.Equal(originalLine.Id, allocation.SalesInvoiceLineId);
            Assert.Equal(2m, allocation.AllocatedAmount);
        });
        Assert.Equal(2, invoice.DiscountLineAllocations.Select(x => x.SalesInvoiceDiscountId).Distinct().Count());

        CompleteInvoice(invoice, "BR01-2026-000201", 201);

        var firstReturn = SalesReturn.Create("RET-MULTI-A", invoice, Guid.NewGuid(), Now.AddMinutes(4), "Partial return");
        var secondReturn = SalesReturn.Create("RET-MULTI-B", invoice, Guid.NewGuid(), Now.AddMinutes(5), "Partial return");
        var first = firstReturn.AddLine(invoice, originalLine.Id, 2m, 0m);
        var second = secondReturn.AddLine(invoice, originalLine.Id, 2m, 2m);

        Assert.Equal(4m, first.OriginalDiscountSnapshot);
        Assert.Equal(4m, second.OriginalDiscountSnapshot);
        Assert.Equal(16m, first.EligibleRefundAmount);
        Assert.Equal(16m, second.EligibleRefundAmount);
        Assert.Equal(invoice.DiscountAmount, first.OriginalDiscountSnapshot + second.OriginalDiscountSnapshot);
        Assert.Equal(invoice.FinalAmount, first.EligibleRefundAmount + second.EligibleRefundAmount);
    }

    [Fact]
    public void AddLine_ShouldPreserveEligibleLineWithZeroShareFromSavedBasketDiscount()
    {
        var invoice = SalesInvoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, Now, Guid.NewGuid());
        invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU-SMALL", "صغير", "Small",
            "قطعة", "Piece", "PCS", 1m, 1m, 1m, 0.001m, 0.001m, 0m);
        invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU-LARGE", "كبير", "Large",
            "قطعة", "Piece", "PCS", 1m, 1m, 1m, 1000m, 1000m, 0m);
        var smallLine = invoice.Lines.OrderBy(x => x.LineNumber).First();

        invoice.AddBasketDiscount(
            DiscountSourceType.BasketPromotion, Guid.NewGuid(), 1, "Tiny basket discount",
            0.001m, Now.AddMinutes(1), invoice.Lines.Select(x => x.Id).ToArray());

        var smallAllocation = Assert.Single(invoice.DiscountLineAllocations.Where(x => x.SalesInvoiceLineId == smallLine.Id));
        Assert.Equal(0m, smallAllocation.AllocatedAmount);
        Assert.Equal(0.001m, invoice.DiscountLineAllocations
            .Where(x => x.SalesInvoiceLineId != smallLine.Id)
            .Sum(x => x.AllocatedAmount));

        CompleteInvoice(invoice, "BR01-2026-000202", 202);

        var salesReturn = SalesReturn.Create("RET-ZERO-SHARE", invoice, Guid.NewGuid(), Now.AddMinutes(4), "Return zero-share line");
        var returnedLine = salesReturn.AddLine(invoice, smallLine.Id, 1m, 0m);

        Assert.Equal(0m, returnedLine.OriginalDiscountSnapshot);
        Assert.Equal(0.001m, returnedLine.EligibleRefundAmount);
    }

    [Fact]
    public void AddBasketDiscount_ShouldResolveLargestRemainderTieByInvoiceLineOrderAndReturnSavedShares()
    {
        var invoice = SalesInvoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, Now, Guid.NewGuid());
        invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU-TIE-1", "أول", "First",
            "قطعة", "Piece", "PCS", 1m, 1m, 1m, 10m, 10m, 0m);
        invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU-TIE-2", "ثان", "Second",
            "قطعة", "Piece", "PCS", 1m, 1m, 1m, 10m, 10m, 0m);
        var lines = invoice.Lines.OrderBy(x => x.LineNumber).ToArray();

        invoice.AddBasketDiscount(
            DiscountSourceType.BasketPromotion, Guid.NewGuid(), 1, "Tie-case basket discount",
            0.001m, Now.AddMinutes(1), lines.Select(x => x.Id).ToArray());

        var firstAllocation = Assert.Single(invoice.DiscountLineAllocations.Where(x => x.SalesInvoiceLineId == lines[0].Id));
        var secondAllocation = Assert.Single(invoice.DiscountLineAllocations.Where(x => x.SalesInvoiceLineId == lines[1].Id));
        Assert.Equal(0.001m, firstAllocation.AllocatedAmount);
        Assert.Equal(0m, secondAllocation.AllocatedAmount);

        CompleteInvoice(invoice, "BR01-2026-000203", 203);

        var firstReturn = SalesReturn.Create("RET-TIE-FIRST", invoice, Guid.NewGuid(), Now.AddMinutes(4), "Return first line");
        var secondReturn = SalesReturn.Create("RET-TIE-SECOND", invoice, Guid.NewGuid(), Now.AddMinutes(5), "Return second line");
        var first = firstReturn.AddLine(invoice, lines[0].Id, 1m, 0m);
        var second = secondReturn.AddLine(invoice, lines[1].Id, 1m, 0m);

        Assert.Equal(0.001m, first.OriginalDiscountSnapshot);
        Assert.Equal(0m, second.OriginalDiscountSnapshot);
        Assert.Equal(9.999m, first.EligibleRefundAmount);
        Assert.Equal(10m, second.EligibleRefundAmount);
    }


    [Fact]
    public void AddLine_ShouldRejectOtherInvoiceUnknownLineAndCumulativeOverReturn()
    {
        var invoice = CreateCompletedInvoice();
        var originalLine = Assert.Single(invoice.Lines);
        var otherInvoice = CreateCompletedInvoice();
        var salesReturn = CreateReturn(invoice);

        Assert.Throws<ArgumentException>(() =>
            salesReturn.AddLine(otherInvoice, originalLine.Id, 1m, 0m));
        Assert.Throws<ArgumentException>(() =>
            salesReturn.AddLine(invoice, Guid.NewGuid(), 1m, 0m));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            salesReturn.AddLine(invoice, originalLine.Id, 1m, 1.1m));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            salesReturn.AddLine(invoice, originalLine.Id, 0m, 0m));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            salesReturn.AddLine(invoice, originalLine.Id, 1m, -0.1m));
    }

    [Fact]
    public void AddLine_ShouldRejectDuplicateOriginalLineInSameReturn()
    {
        var invoice = CreateCompletedInvoice();
        var originalLine = Assert.Single(invoice.Lines);
        var salesReturn = CreateReturn(invoice);
        salesReturn.AddLine(invoice, originalLine.Id, 0.5m, 0m);

        Assert.Throws<InvalidOperationException>(() =>
            salesReturn.AddLine(invoice, originalLine.Id, 0.5m, 0.5m));
    }

    [Fact]
    public void SubmitForInspection_ShouldRequireLinesAndPreventFurtherModification()
    {
        var invoice = CreateCompletedInvoice();
        var originalLine = Assert.Single(invoice.Lines);
        var salesReturn = CreateReturn(invoice);

        Assert.Throws<InvalidOperationException>(salesReturn.SubmitForInspection);
        salesReturn.AddLine(invoice, originalLine.Id, 1m, 0m);
        salesReturn.SubmitForInspection();

        Assert.Equal(SalesReturnStatus.PendingInspection, salesReturn.Status);
        Assert.Throws<InvalidOperationException>(salesReturn.SubmitForInspection);
        Assert.Throws<InvalidOperationException>(() =>
            salesReturn.AddLine(invoice, Guid.NewGuid(), 0.5m, 0m));
    }

    [Fact]
    public void StatusValues_ShouldMatchApprovedPhysicalSchema()
    {
        Assert.Equal((byte)1, (byte)SalesReturnStatus.Requested);
        Assert.Equal((byte)2, (byte)SalesReturnStatus.PendingInspection);
        Assert.Equal((byte)3, (byte)SalesReturnStatus.Inspected);
        Assert.Equal((byte)4, (byte)SalesReturnStatus.DispositionPending);
        Assert.Equal((byte)5, (byte)SalesReturnStatus.Completed);
        Assert.Equal((byte)6, (byte)SalesReturnStatus.Rejected);
    }
}
