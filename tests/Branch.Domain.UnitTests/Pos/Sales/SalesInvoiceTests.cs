using Branch.Domain.Pos.Payments;
using Branch.Domain.Pos.Sales;
using Xunit;

namespace Branch.Domain.UnitTests.Pos.Sales;

/// <summary>
/// يختبر قواعد مسودة فاتورة POS ولقطات البنود وتخصيص الدفعات والإكمال والإلغاء.
/// </summary>
public sealed class SalesInvoiceTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private static SalesInvoice CreateDraft()
        => SalesInvoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, Now, Guid.NewGuid());

    private static void AddLine(SalesInvoice invoice, decimal gross = 20m, decimal discount = 0m)
    {
        invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU-01", "منتج", "Product",
            "قطعة", "Piece", "PCS", 2m, 2m, 1m, 10m, gross, discount);
        if (discount > 0)
            invoice.AddLineDiscount(invoice.Lines.Last().Id, DiscountSourceType.ProductPromotion,
                Guid.NewGuid(), 1, "Product promotion", discount, Now.AddSeconds(invoice.Lines.Count));
    }

    private static PaymentTransaction CreateConfirmedPayment(
        SalesInvoice invoice,
        decimal amount,
        string currencyCode = "JOD",
        Guid? cashierShiftId = null,
        Guid? posDeviceId = null)
    {
        var payment = PaymentTransaction.InitiatePos(
            Guid.NewGuid(),
            cashierShiftId ?? invoice.CashierShiftId,
            posDeviceId ?? invoice.PosDeviceId,
            Guid.NewGuid(),
            invoice.Id,
            amount,
            currencyCode,
            Guid.NewGuid(),
            Now);
        payment.ConfirmByCashier(Guid.NewGuid(), Now.AddMinutes(1));
        return payment;
    }

    [Fact]
    public void CreateDraft_ShouldGenerateIdentityAndKeepSequenceUnassigned()
    {
        var invoice = CreateDraft();

        Assert.NotEqual(Guid.Empty, invoice.Id);
        Assert.Equal(SalesInvoiceStatus.Draft, invoice.Status);
        Assert.Equal("JOD", invoice.CurrencyCode);
        Assert.Equal(0, invoice.SequenceNumber);
        Assert.Empty(invoice.Lines);
    }

    [Fact]
    public void AddLine_ShouldStoreHistoricalSnapshotsAndCalculateTotals()
    {
        var invoice = CreateDraft();

        AddLine(invoice, 20m, 2m);

        var line = Assert.Single(invoice.Lines);
        Assert.Equal("SKU-01", line.Sku);
        Assert.Equal("منتج", line.ProductNameAr);
        Assert.Equal("Product", line.ProductNameEn);
        Assert.Equal(20m, invoice.SubtotalAmount);
        Assert.Equal(2m, invoice.DiscountAmount);
        Assert.Equal(18m, invoice.FinalAmount);
        Assert.Equal(18m, line.NetLineAmount);
    }

    [Fact]
    public void AddLine_ShouldPreserveExactLocalizedNameSnapshots()
    {
        var invoice = CreateDraft();

        invoice.AddLine(
            Guid.NewGuid(),
            Guid.NewGuid(),
            " SKU-01 ",
            " منتج ",
            " Product ",
            " قطعة ",
            " Piece ",
            " PCS ",
            1m,
            1m,
            1m,
            10m,
            10m,
            0m);

        var line = Assert.Single(invoice.Lines);

        Assert.Equal("منتج", line.ProductNameAr.Trim());
        Assert.Equal(" منتج ", line.ProductNameAr);
        Assert.Equal(" Product ", line.ProductNameEn);
        Assert.Equal(" قطعة ", line.UnitNameAr);
        Assert.Equal(" Piece ", line.UnitNameEn);
        Assert.Equal("SKU-01", line.Sku);
        Assert.Equal("PCS", line.UnitCode);
    }

    [Fact]
    public void AddLineDiscount_ShouldSnapshotProductPromotionAndReconcileLineDiscount()
    {
        var invoice = CreateDraft();
        AddLine(invoice, 20m, 3m);
        var line = Assert.Single(invoice.Lines);

        var productPromotion = Assert.Single(invoice.Discounts);
        Assert.Equal(line.Id, productPromotion.SalesInvoiceLineId);
        Assert.Equal(DiscountSourceType.ProductPromotion, productPromotion.DiscountSourceType);
        Assert.Equal(3m, productPromotion.DiscountAmount);
        Assert.Equal(3m, invoice.Discounts.Sum(x => x.DiscountAmount));

        Assert.Throws<InvalidOperationException>(() => invoice.AddLineDiscount(
            line.Id, DiscountSourceType.ProductPromotion, productPromotion.SourceDefinitionId,
            1, "Duplicate promotion", 1m, Now.AddMinutes(2)));
    }

    [Fact]
    public void AddLineDiscount_ShouldAllowOnePromotionAcrossDifferentLines()
    {
        var invoice = CreateDraft();
        invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU-1", "منتج 1", "Product 1",
            "قطعة", "Piece", "PCS", 1m, 1m, 1m, 10m, 10m, 1m);
        invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU-2", "منتج 2", "Product 2",
            "قطعة", "Piece", "PCS", 1m, 1m, 1m, 10m, 10m, 1m);
        var lines = invoice.Lines.ToArray();
        var promotionId = Guid.NewGuid();

        invoice.AddLineDiscount(lines[0].Id, DiscountSourceType.ProductPromotion,
            promotionId, 1, "Multi-line promotion", 1m, Now.AddMinutes(1));
        invoice.AddLineDiscount(lines[1].Id, DiscountSourceType.ProductPromotion,
            promotionId, 1, "Multi-line promotion", 1m, Now.AddMinutes(1));

        Assert.Equal(2, invoice.Discounts.Count);
        Assert.All(invoice.Discounts, x => Assert.Equal(promotionId, x.SourceDefinitionId));
    }

    [Fact]
    public void AddLineDiscount_ShouldPreventCouponReuseAcrossInvoiceLines()
    {
        var invoice = CreateDraft();
        invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU-1", "منتج 1", "Product 1",
            "قطعة", "Piece", "PCS", 1m, 1m, 1m, 10m, 10m, 1m);
        invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU-2", "منتج 2", "Product 2",
            "قطعة", "Piece", "PCS", 1m, 1m, 1m, 10m, 10m, 1m);
        var lines = invoice.Lines.ToArray();
        var couponId = Guid.NewGuid();

        invoice.AddLineDiscount(lines[0].Id, DiscountSourceType.Coupon,
            couponId, 1, "Coupon", 1m, Now.AddMinutes(1));

        Assert.Throws<InvalidOperationException>(() => invoice.AddLineDiscount(
            lines[1].Id, DiscountSourceType.Coupon, couponId,
            1, "Coupon", 1m, Now.AddMinutes(1)));
    }

    [Fact]
    public void AddLineDiscount_ShouldRejectUnknownLineAndAmountAboveLineDiscount()
    {
        var invoice = CreateDraft();
        AddLine(invoice, 20m, 2m);
        var line = Assert.Single(invoice.Lines);

        Assert.Throws<ArgumentException>(() => invoice.AddLineDiscount(
            Guid.NewGuid(), DiscountSourceType.ProductPromotion, Guid.NewGuid(),
            1, "Promotion", 1m, Now.AddMinutes(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => invoice.AddLineDiscount(
            line.Id, DiscountSourceType.ProductPromotion, Guid.NewGuid(),
            1, "Promotion", 3m, Now.AddMinutes(1)));
    }

    [Fact]
    public void AddBasketDiscount_ShouldAllocateExactAmountByLargestRemainder()
    {
        var invoice = CreateDraft();
        for (var index = 0; index < 4; index++)
        {
            invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), $"SKU-{index}", "منتج", "Product",
                "قطعة", "Piece", "PCS", 1m, 1m, 1m, 10m, 10m, 0m);
        }

        var eligibleLineIds = invoice.Lines.Take(3).Select(x => x.Id).ToArray();
        invoice.AddBasketDiscount(
            DiscountSourceType.BasketPromotion,
            Guid.NewGuid(),
            1,
            "Basket promotion",
            1.001m,
            Now.AddMinutes(1),
            eligibleLineIds);

        var allocations = invoice.DiscountLineAllocations.OrderBy(x =>
            invoice.Lines.Single(line => line.Id == x.SalesInvoiceLineId).LineNumber).ToArray();

        Assert.Equal(3, allocations.Length);
        Assert.Equal(new[] { 0.334m, 0.334m, 0.333m }, allocations.Select(x => x.AllocatedAmount));
        Assert.All(allocations, x => Assert.Equal(10m, x.AllocationBasisAmount));
        Assert.Equal(1.001m, allocations.Sum(x => x.AllocatedAmount));
        Assert.Equal(1.001m, invoice.DiscountAmount);
        Assert.Equal(38.999m, invoice.FinalAmount);
        Assert.Single(invoice.Discounts);
    }

    [Fact]
    public void AddBasketDiscount_ShouldUseRemainingLineBasisForLaterDiscounts()
    {
        var invoice = CreateDraft();
        AddLine(invoice);
        AddLine(invoice);

        var lineIds = invoice.Lines.Select(x => x.Id).ToArray();
        invoice.AddBasketDiscount(
            DiscountSourceType.BasketPromotion, Guid.NewGuid(), 1,
            "First promotion", 2m, Now.AddMinutes(1), lineIds);
        invoice.AddBasketDiscount(
            DiscountSourceType.Coupon, Guid.NewGuid(), 1,
            "Second coupon", 1.5m, Now.AddMinutes(2), new[] { lineIds[0] });

        var firstDiscountAllocation = invoice.DiscountLineAllocations
            .Single(x => x.SalesInvoiceDiscountId == invoice.Discounts.First().Id &&
                         x.SalesInvoiceLineId == lineIds[0]);
        var secondDiscountAllocation = invoice.DiscountLineAllocations
            .Single(x => x.SalesInvoiceDiscountId == invoice.Discounts.Last().Id);

        Assert.Equal(20m, firstDiscountAllocation.AllocationBasisAmount);
        Assert.Equal(19m, secondDiscountAllocation.AllocationBasisAmount);
        Assert.Equal(1.5m, secondDiscountAllocation.AllocatedAmount);
        Assert.Equal(3.5m, invoice.DiscountAmount);
        Assert.Equal(36.5m, invoice.FinalAmount);
    }

    [Fact]
    public void AddBasketDiscount_ShouldRetainZeroShareForEligibleLines()
    {
        var invoice = CreateDraft();
        invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU-1", "منتج", "Product",
            "قطعة", "Piece", "PCS", 1m, 1m, 1m, 1000m, 1000m, 0m);
        invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU-2", "منتج", "Product",
            "قطعة", "Piece", "PCS", 1m, 1m, 1m, 1000m, 1000m, 0m);

        invoice.AddBasketDiscount(
            DiscountSourceType.BasketPromotion, Guid.NewGuid(), 1,
            "Tiny promotion", 0.001m, Now.AddMinutes(1), invoice.Lines.Select(x => x.Id).ToArray());

        var allocations = invoice.DiscountLineAllocations.OrderBy(x =>
            invoice.Lines.Single(line => line.Id == x.SalesInvoiceLineId).LineNumber).ToArray();

        Assert.Equal(new[] { 0.001m, 0m }, allocations.Select(x => x.AllocatedAmount));
        Assert.Equal(0.001m, allocations.Sum(x => x.AllocatedAmount));
    }

    [Fact]
    public void AddBasketDiscount_ShouldRejectUnknownLinesAndAddingLinesAfterDiscount()
    {
        var invoice = CreateDraft();
        AddLine(invoice);

        Assert.Throws<ArgumentException>(() => invoice.AddBasketDiscount(
            DiscountSourceType.BasketPromotion, Guid.NewGuid(), 1,
            "Promotion", 1m, Now.AddMinutes(1), new[] { Guid.NewGuid() }));

        invoice.AddBasketDiscount(
            DiscountSourceType.BasketPromotion, Guid.NewGuid(), 1,
            "Promotion", 1m, Now.AddMinutes(1), invoice.Lines.Select(x => x.Id).ToArray());

        Assert.Throws<InvalidOperationException>(() => AddLine(invoice));
    }

    [Fact]
    public void AddLine_ShouldRejectInvalidQuantityAndDiscount()
    {
        var invoice = CreateDraft();
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU", "اسم", "Name", "قطعة", "Piece", "PCS",
                0m, 1m, 1m, 1m, 1m, 0m));
        Assert.Throws<ArgumentException>(() =>
            invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU", "اسم", "Name", "قطعة", "Piece", "PCS",
                1m, 1m, 1m, 1m, 1m, 2m));
    }

    [Fact]
    public void AddLine_ShouldRequireManualWeightActorOnlyForManualWeight()
    {
        var invoice = CreateDraft();
        Assert.Throws<ArgumentException>(() =>
            invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU", "اسم", "Name", "قطعة", "Piece", "PCS",
                1m, 1m, 1m, 1m, 1m, 0m, 2, null));
    }

    [Fact]
    public void Complete_ShouldRejectLineDiscountWithoutMatchingSourceSnapshot()
    {
        var invoice = CreateDraft();
        invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU-01", "منتج", "Product",
            "قطعة", "Piece", "PCS", 2m, 2m, 1m, 10m, 20m, 2m);

        var payment = CreateConfirmedPayment(invoice, 18m);
        invoice.AddConfirmedPaymentAllocation(payment, 18m, Now.AddMinutes(2), Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() =>
            invoice.Complete("BR01-2026-000010", 2026, 10, Now.AddMinutes(3)));
        Assert.Equal(SalesInvoiceStatus.Draft, invoice.Status);
    }

    [Fact]
    public void Complete_ShouldRequireFullConfirmedPayment()
    {
        var invoice = CreateDraft();
        AddLine(invoice, 20m);

        Assert.Throws<InvalidOperationException>(() => invoice.Complete("BR01-2026-000001", 2026, 1, Now.AddMinutes(2)));

        var payment = CreateConfirmedPayment(invoice, 20m);
        invoice.AddConfirmedPaymentAllocation(payment, 19m, Now.AddMinutes(2), Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() => invoice.Complete("BR01-2026-000001", 2026, 1, Now.AddMinutes(3)));
    }

    [Fact]
    public void Complete_ShouldRequireConfirmedPaymentForSameInvoice()
    {
        var invoice = CreateDraft();
        AddLine(invoice, 20m);
        var otherPayment = PaymentTransaction.InitiatePos(
            Guid.NewGuid(), invoice.CashierShiftId, invoice.PosDeviceId, Guid.NewGuid(),
            Guid.NewGuid(), 20m, "JOD", Guid.NewGuid(), Now);
        otherPayment.ConfirmByCashier(Guid.NewGuid(), Now.AddMinutes(1));

        Assert.Throws<ArgumentException>(() =>
            invoice.AddConfirmedPaymentAllocation(otherPayment, 20m, Now.AddMinutes(2), Guid.NewGuid()));
    }

    [Fact]
    public void Complete_ShouldCompleteOnlyAfterExactConfirmedAllocations()
    {
        var invoice = CreateDraft();
        AddLine(invoice, 20m, 2m);
        var cash = CreateConfirmedPayment(invoice, 10m);
        var card = CreateConfirmedPayment(invoice, 8m);
        invoice.AddConfirmedPaymentAllocation(cash, 10m, Now.AddMinutes(2), Guid.NewGuid());
        invoice.AddConfirmedPaymentAllocation(card, 8m, Now.AddMinutes(2), Guid.NewGuid());

        invoice.Complete("BR01-2026-000001", 2026, 1, Now.AddMinutes(3));

        Assert.Equal(SalesInvoiceStatus.Completed, invoice.Status);
        Assert.Equal("BR01-2026-000001", invoice.InvoiceNumber);
        Assert.Equal(2026, invoice.SequenceYear);
        Assert.Equal(1, invoice.SequenceNumber);
        Assert.Equal(2, invoice.PaymentAllocations.Count);
        Assert.Throws<InvalidOperationException>(() => AddLine(invoice));
    }

    [Fact]
    public void CompleteWithAttributeSnapshots_RequiresExactLinesAndPreservesTypedFalseZeroAndTextValues()
    {
        var invoice = CreateDraft();
        AddLine(invoice);
        var line = Assert.Single(invoice.Lines);
        var payment = CreateConfirmedPayment(invoice, 20m);
        invoice.AddConfirmedPaymentAllocation(payment, 20m, Now.AddMinutes(2), Guid.NewGuid());

        var inputs = new SalesInvoiceLineAttributeSnapshotInput[]
        {
            new("COLOR", "اللون", "Color", SalesInvoiceAttributeValueType.Text,
                " أزرق ", " Blue ", null, null, null, 0),
            new("WEIGHT", "الوزن", "Weight", SalesInvoiceAttributeValueType.Number,
                null, null, 0m, null, null, 1),
            new("SEALED", "مختوم", "Sealed", SalesInvoiceAttributeValueType.Boolean,
                null, null, null, false, null, 2)
        };
        var byLine = new Dictionary<Guid, IReadOnlyCollection<SalesInvoiceLineAttributeSnapshotInput>>
        {
            [line.Id] = inputs
        };

        invoice.CompleteWithAttributeSnapshots("BR01-2026-000020", 2026, 20, Now.AddMinutes(3), byLine);

        Assert.Equal(SalesInvoiceStatus.Completed, invoice.Status);
        Assert.Equal(3, line.GetAttributeSnapshots().Count);
        Assert.Equal(" أزرق ", line.GetAttributeSnapshots().First().TextValueAr);
        Assert.Equal(0m, line.GetAttributeSnapshots().ElementAt(1).NumberValue);
        Assert.False(line.GetAttributeSnapshots().ElementAt(2).BooleanValue);
    }

    [Fact]
    public void CompleteWithAttributeSnapshots_RejectsHalfLocalizedValuesWithoutMutatingInvoice()
    {
        var invoice = CreateDraft();
        AddLine(invoice);
        var line = Assert.Single(invoice.Lines);
        var payment = CreateConfirmedPayment(invoice, 20m);
        invoice.AddConfirmedPaymentAllocation(payment, 20m, Now.AddMinutes(2), Guid.NewGuid());
        var invalid = new SalesInvoiceLineAttributeSnapshotInput("COLOR", "اللون", "Color",
            SalesInvoiceAttributeValueType.Text, "أزرق", null, null, null, null, 0);

        Assert.Throws<ArgumentException>(() => invoice.CompleteWithAttributeSnapshots("BR01-2026-000021", 2026, 21,
            Now.AddMinutes(3), new Dictionary<Guid, IReadOnlyCollection<SalesInvoiceLineAttributeSnapshotInput>>
            { [line.Id] = new[] { invalid } }));
        Assert.Equal(SalesInvoiceStatus.Draft, invoice.Status);
        Assert.Empty(line.GetAttributeSnapshots());
    }

    [Fact]
    public void AddConfirmedPaymentAllocation_ShouldRejectOverAllocationAndDuplicates()
    {
        var invoice = CreateDraft();
        AddLine(invoice, 20m);
        var payment = CreateConfirmedPayment(invoice, 10m);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            invoice.AddConfirmedPaymentAllocation(payment, 11m, Now.AddMinutes(2), Guid.NewGuid()));

        invoice.AddConfirmedPaymentAllocation(payment, 10m, Now.AddMinutes(2), Guid.NewGuid());
        Assert.Throws<InvalidOperationException>(() =>
            invoice.AddConfirmedPaymentAllocation(payment, 10m, Now.AddMinutes(2), Guid.NewGuid()));
    }

    [Fact]
    public void AddConfirmedPaymentAllocation_ShouldRejectMismatchedShiftDeviceAndCurrency()
    {
        var invoice = CreateDraft();
        AddLine(invoice, 20m);

        var wrongShift = CreateConfirmedPayment(invoice, 5m, cashierShiftId: Guid.NewGuid());
        Assert.Throws<ArgumentException>(() =>
            invoice.AddConfirmedPaymentAllocation(wrongShift, 5m, Now.AddMinutes(2), Guid.NewGuid()));

        var wrongDevice = CreateConfirmedPayment(invoice, 5m, posDeviceId: Guid.NewGuid());
        Assert.Throws<ArgumentException>(() =>
            invoice.AddConfirmedPaymentAllocation(wrongDevice, 5m, Now.AddMinutes(2), Guid.NewGuid()));

        var wrongCurrency = CreateConfirmedPayment(invoice, 5m, currencyCode: "USD");
        Assert.Throws<ArgumentException>(() =>
            invoice.AddConfirmedPaymentAllocation(wrongCurrency, 5m, Now.AddMinutes(2), Guid.NewGuid()));
    }

    [Fact]
    public void AddConfirmedPaymentAllocation_ShouldRejectAllocationBeforeConfirmation()
    {
        var invoice = CreateDraft();
        AddLine(invoice, 20m);
        var payment = CreateConfirmedPayment(invoice, 10m);

        Assert.Throws<ArgumentException>(() =>
            invoice.AddConfirmedPaymentAllocation(payment, 10m, Now, Guid.NewGuid()));
    }

    [Fact]
    public void CancelDraft_ShouldRequireReasonAndKeepCompletedInvoiceImmutable()
    {
        var invoice = CreateDraft();
        Assert.Throws<ArgumentException>(() => invoice.CancelDraft(Guid.NewGuid(), Now.AddMinutes(1), " "));
        invoice.CancelDraft(Guid.NewGuid(), Now.AddMinutes(1), "Duplicate cart");
        Assert.Equal(SalesInvoiceStatus.Cancelled, invoice.Status);
        Assert.Throws<InvalidOperationException>(() => AddLine(invoice));
    }

    [Fact]
    public void Complete_ShouldRoundFinalPayableOnceAwayFromZero()
    {
        var invoice = CreateDraft();
        invoice.AddLine(Guid.NewGuid(), Guid.NewGuid(), "SKU-ROUND", "منتج", "Product", "قطعة", "Piece", "PCS",
            1m, 1m, 1m, 20.005m, 20.005m, 0m);
        var payment = CreateConfirmedPayment(invoice, 20.01m);
        invoice.AddConfirmedPaymentAllocation(payment, 20.01m, Now.AddMinutes(2), Guid.NewGuid());

        invoice.Complete("BR01-2026-000002", 2026, 2, Now.AddMinutes(3));

        Assert.Equal(20.01m, invoice.FinalAmount);
    }

    [Fact]
    public void CreateDraft_ShouldRejectEmptyIdentityAndNonUtcTime()
    {
        Assert.Throws<ArgumentException>(() =>
            SalesInvoice.CreateDraft(Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), null, Now, Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() =>
            SalesInvoice.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null,
                DateTime.SpecifyKind(Now, DateTimeKind.Local), Guid.NewGuid()));
    }
}
