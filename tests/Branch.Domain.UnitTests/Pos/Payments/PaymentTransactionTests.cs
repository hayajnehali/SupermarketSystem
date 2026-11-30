using Branch.Domain.Pos.Payments;
using Xunit;

namespace Branch.Domain.UnitTests.Pos.Payments;

/// <summary>
/// يختبر إنشاء معاملة دفع POS وربط سياقها التشغيلي وانتقالاتها ومصدر التأكيد وثبات النتائج النهائية.
/// </summary>
public sealed class PaymentTransactionTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    private static PaymentTransaction CreateTransaction()
        => PaymentTransaction.InitiatePos(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            25.500m,
            "JOD",
            Guid.NewGuid(),
            Now);

    [Fact]
    public void InitiatePos_ShouldCreateInitiatedTransactionWithRequiredPOSContext()
    {
        var branchId = Guid.NewGuid();
        var shiftId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();
        var paymentMethodId = Guid.NewGuid();
        var invoiceId = Guid.NewGuid();
        var operationId = Guid.NewGuid();

        var payment = PaymentTransaction.InitiatePos(
            branchId, shiftId, deviceId, paymentMethodId, invoiceId, 25.500m, "JOD", operationId, Now);

        Assert.NotEqual(Guid.Empty, payment.Id);
        Assert.Equal(branchId, payment.BranchId);
        Assert.Equal(shiftId, payment.CashierShiftId);
        Assert.Equal(deviceId, payment.POSDeviceId);
        Assert.Equal(PaymentSourceType.PosInvoice, payment.SourceType);
        Assert.Equal(paymentMethodId, payment.PaymentMethodId);
        Assert.Equal(invoiceId, payment.SourceTransactionId);
        Assert.Equal(operationId, payment.IdempotencyKey);
        Assert.Equal(25.500m, payment.Amount);
        Assert.Equal("JOD", payment.CurrencyCode);
        Assert.Equal(PaymentTransactionStatus.Initiated, payment.TransactionStatus);
        Assert.Null(payment.ConfirmedAtUtc);
        Assert.Equal(PaymentConfirmationSource.CashierRecorded, payment.ConfirmationSource);
        Assert.Null(payment.ConfirmedByEmployeeId);
        Assert.Null(payment.ExternalReference);
    }

    [Fact]
    public void InitiatePos_ShouldRejectEmptyIdentities()
    {
        Assert.Throws<ArgumentException>(() =>
            PaymentTransaction.InitiatePos(Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1m, "JOD", Guid.NewGuid(), Now));
        Assert.Throws<ArgumentException>(() =>
            PaymentTransaction.InitiatePos(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1m, "JOD", Guid.NewGuid(), Now));
        Assert.Throws<ArgumentException>(() =>
            PaymentTransaction.InitiatePos(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), 1m, "JOD", Guid.NewGuid(), Now));
        Assert.Throws<ArgumentException>(() =>
            PaymentTransaction.InitiatePos(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), 1m, "JOD", Guid.NewGuid(), Now));
        Assert.Throws<ArgumentException>(() =>
            PaymentTransaction.InitiatePos(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, 1m, "JOD", Guid.NewGuid(), Now));
        Assert.Throws<ArgumentException>(() =>
            PaymentTransaction.InitiatePos(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1m, "JOD", Guid.Empty, Now));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void InitiatePos_ShouldRejectNonPositiveAmount(decimal amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            PaymentTransaction.InitiatePos(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), amount, "JOD", Guid.NewGuid(), Now));
    }

    [Theory]
    [InlineData("")]
    [InlineData("JD")]
    [InlineData("jod")]
    [InlineData("JOD ")]
    public void InitiatePos_ShouldRejectInvalidCurrencyCode(string currencyCode)
    {
        Assert.Throws<ArgumentException>(() =>
            PaymentTransaction.InitiatePos(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1m, currencyCode, Guid.NewGuid(), Now));
    }

    [Fact]
    public void InitiatePos_ShouldRejectNonUtcTimestamp()
    {
        Assert.Throws<ArgumentException>(() =>
            PaymentTransaction.InitiatePos(
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1m, "JOD", Guid.NewGuid(),
                DateTime.SpecifyKind(Now, DateTimeKind.Local)));
    }

    [Fact]
    public void MarkPending_ShouldMoveOnlyInitiatedTransactionToPending()
    {
        var payment = CreateTransaction();

        payment.MarkPending();

        Assert.Equal(PaymentTransactionStatus.Pending, payment.TransactionStatus);
        Assert.Null(payment.ConfirmedAtUtc);
        Assert.Equal(PaymentConfirmationSource.CashierRecorded, payment.ConfirmationSource);
    }

    [Fact]
    public void ConfirmByCashier_ShouldRecordActorTimeSourceAndOptionalTerminalReference()
    {
        var payment = CreateTransaction();
        var employeeId = Guid.NewGuid();

        payment.MarkPending();
        payment.ConfirmByCashier(employeeId, Now.AddMinutes(2), " BANK-REF-123 ");

        Assert.Equal(PaymentTransactionStatus.Confirmed, payment.TransactionStatus);
        Assert.Equal(employeeId, payment.ConfirmedByEmployeeId);
        Assert.Equal(Now.AddMinutes(2), payment.ConfirmedAtUtc);
        Assert.Equal(PaymentConfirmationSource.CashierRecorded, payment.ConfirmationSource);
        Assert.Equal("BANK-REF-123", payment.ExternalReference);
        Assert.Null(payment.FailureCode);
        Assert.Null(payment.FailureDescription);
    }

    [Fact]
    public void ConfirmByCashier_ShouldRejectInvalidActorAndTimestamp()
    {
        var payment = CreateTransaction();

        Assert.Throws<ArgumentException>(() => payment.ConfirmByCashier(Guid.Empty, Now.AddMinutes(1)));
        Assert.Throws<ArgumentException>(() => payment.ConfirmByCashier(Guid.NewGuid(), DateTime.SpecifyKind(Now, DateTimeKind.Local)));
        Assert.Throws<ArgumentException>(() => payment.ConfirmByCashier(Guid.NewGuid(), Now.AddMinutes(-1)));
    }

    [Fact]
    public void ConfirmByCashier_ShouldRejectOverlongExternalReference()
    {
        var payment = CreateTransaction();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            payment.ConfirmByCashier(Guid.NewGuid(), Now.AddMinutes(1), new string('R', 151)));
    }

    [Fact]
    public void Fail_ShouldStoreSanitizedFailureDetails()
    {
        var payment = CreateTransaction();

        payment.Fail(" DECLINED ", " Bank terminal declined ");

        Assert.Equal(PaymentTransactionStatus.Failed, payment.TransactionStatus);
        Assert.Equal("DECLINED", payment.FailureCode);
        Assert.Equal("Bank terminal declined", payment.FailureDescription);
        Assert.Equal(PaymentConfirmationSource.CashierRecorded, payment.ConfirmationSource);
    }

    [Fact]
    public void Fail_ShouldRejectInvalidFailureDetails()
    {
        var payment = CreateTransaction();

        Assert.Throws<ArgumentException>(() => payment.Fail(" "));
        Assert.Throws<ArgumentException>(() => payment.Fail(new string('C', 81)));
        Assert.Throws<ArgumentOutOfRangeException>(() => payment.Fail("DECLINED", new string('D', 501)));
    }

    [Fact]
    public void Cancel_ShouldCancelNonTerminalTransaction()
    {
        var payment = CreateTransaction();

        payment.Cancel();

        Assert.Equal(PaymentTransactionStatus.Cancelled, payment.TransactionStatus);
    }

    [Fact]
    public void TerminalTransactions_ShouldRejectFurtherChanges()
    {
        var confirmed = CreateTransaction();
        confirmed.ConfirmByCashier(Guid.NewGuid(), Now.AddMinutes(1));
        Assert.Throws<InvalidOperationException>(() => confirmed.MarkPending());
        Assert.Throws<InvalidOperationException>(() => confirmed.Cancel());
        Assert.Throws<InvalidOperationException>(() => confirmed.Fail("DECLINED"));
        Assert.Throws<InvalidOperationException>(() => confirmed.ConfirmByCashier(Guid.NewGuid(), Now.AddMinutes(2)));

        var failed = CreateTransaction();
        failed.Fail("DECLINED");
        Assert.Throws<InvalidOperationException>(() => failed.Cancel());

        var cancelled = CreateTransaction();
        cancelled.Cancel();
        Assert.Throws<InvalidOperationException>(() => cancelled.Fail("DECLINED"));
    }
}
