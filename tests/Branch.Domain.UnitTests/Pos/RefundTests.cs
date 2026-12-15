using Branch.Domain.Pos.Payments;
using Xunit;

namespace Branch.Domain.UnitTests.Pos;

/// <summary>
/// اختبارات استرداد POS النقدي، تخصيص المبالغ على وسائل الدفع الأصلية، وموافقة Central.
/// </summary>
public sealed class RefundTests
{
    [Fact]
    public void ElectronicTenderRefund_RequiresCentralApprovalBeforeCashPayout()
    {
        var now = DateTime.UtcNow;
        var refund = Refund.CreatePosRefund(PaymentRefundSourceType.PosReturn, Guid.NewGuid(), 10m, "JOD",
            Guid.NewGuid(), true, true, Guid.NewGuid(), now, "Customer return", Guid.NewGuid());
        refund.AddLine(Guid.NewGuid(), 1m, 10m);
        refund.AllocateToOriginalTender(Guid.NewGuid(), 10m);
        refund.Submit();
        Assert.Equal(PaymentRefundStatus.PendingApproval, refund.Status);
        Assert.Throws<InvalidOperationException>(() => refund.CompleteCashPayout(now));
        refund.ApplyCentralDecision(true, Guid.NewGuid());
        refund.CompleteCashPayout(now);
        Assert.Equal(PaymentRefundStatus.Completed, refund.Status);
    }
    [Fact]
    public void CashTenderRefund_CanProceedWithoutCentralExceptionApproval()
    {
        var now = DateTime.UtcNow;
        var refund = Refund.CreatePosRefund(PaymentRefundSourceType.PosReturn, Guid.NewGuid(), 5m, "JOD",
            Guid.NewGuid(), true, false, Guid.NewGuid(), now, "Cash sale return", Guid.NewGuid());
        refund.AddLine(null, null, 5m, "Manual adjustment");
        refund.AllocateToOriginalTender(Guid.NewGuid(), 5m);
        refund.Submit();
        Assert.Equal(PaymentRefundStatus.Processing, refund.Status);
        refund.CompleteCashPayout(now);
        Assert.Equal(PaymentRefundStatus.Completed, refund.Status);
    }
}
