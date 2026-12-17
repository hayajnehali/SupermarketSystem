using Central.Domain.Online;
using Central.Domain.Payments;
using Xunit;

namespace Central.Domain.UnitTests;

/// <summary>
/// يتحقق من قواعد الحجز والتوصيل والدفع والمطابقة المضافة في دفعة تغطية المرحلة الثامنة.
/// </summary>
public sealed class PhaseEightOperationalCoverageTests
{
    [Fact]
    public void Online_store_reservation_uses_fixed_deadline_and_refuses_late_payment()
    {
        var at = DateTime.UtcNow;
        var order = OnlineOrder.Create("WEB-1", Guid.NewGuid(), Guid.NewGuid(), OrderSourceType.OnlineStore, OrderFulfillmentType.Delivery, at);
        var reservation = order.AddReservation(at, Guid.NewGuid());
        Assert.Equal(at.AddMinutes(15), reservation.ExpiresAtUtc);
        reservation.Accept();
        Assert.Throws<InvalidOperationException>(() => reservation.ConfirmPayment(at.AddMinutes(16)));
        reservation.ConfirmPayment(at.AddMinutes(14));
        Assert.Equal(OrderReservationStatus.PaymentConfirmed, reservation.Status);
    }

    [Fact]
    public void Delivery_city_owns_areas_and_rejects_overlapping_fee_periods()
    {
        var city = DeliveryCity.Create("AMM", "عمان"); var area = city.AddArea("WST", "الغرب"); var from = DateTime.UtcNow;
        area = Assert.IsType<DeliveryArea>(city.Areas.Single());
        city.AddFeeRule(area.Id, 2.5m, from, from.AddDays(10));
        Assert.Throws<InvalidOperationException>(() => city.AddFeeRule(area.Id, 3m, from.AddDays(5)));
    }

    [Fact]
    public void Payment_provider_never_accepts_secret_values_as_configuration_payload()
    {
        var provider = PaymentProvider.Create("PAY", "مزود", Guid.NewGuid()); provider.Activate(["JOD"]);
        var account = provider.AddAccount("MERCHANT", PaymentProviderEnvironment.Production, "merchant-01");
        var config = provider.ConfigureAccount(account.Id, "vault://payment/credential", "vault://payment/webhook", DateTime.UtcNow, null,
            [new KeyValuePair<string, string>("mode", "online")]);
        Assert.Equal("online", config.PublicConfiguration["mode"]);
        Assert.Throws<InvalidOperationException>(() => provider.ConfigureAccount(account.Id, "vault://next", null, DateTime.UtcNow.AddMinutes(-1), null, []));
    }

    [Fact]
    public void Online_payment_resolves_ambiguous_attempt_before_retry_and_deduplicates_events()
    {
        var payment = OnlinePaymentTransaction.Initiate(Guid.NewGuid(), Guid.NewGuid(), 10m, "JOD", Guid.NewGuid());
        var attempt = payment.StartAttempt(Guid.NewGuid(), DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => payment.StartAttempt(Guid.NewGuid(), DateTime.UtcNow.AddSeconds(1)));
        payment.ApplyOutcome(attempt.Id, PaymentAttemptStatus.TimedOut, DateTime.UtcNow.AddSeconds(2));
        var retry = payment.StartAttempt(Guid.NewGuid(), DateTime.UtcNow.AddSeconds(3));
        payment.ApplyOutcome(retry.Id, PaymentAttemptStatus.Confirmed, DateTime.UtcNow.AddSeconds(4));
        Assert.Equal(OnlinePaymentStatus.Confirmed, payment.Status);
        payment.ReceiveEvent("evt-1", PaymentProviderPayloadFormat.Json, "{\"event\":1}", "adapter-v1", "schema-v1", DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => payment.ReceiveEvent("evt-1", PaymentProviderPayloadFormat.Json, "{\"event\":1}", "adapter-v1", null, DateTime.UtcNow));
    }

    [Fact]
    public void Payment_reconciliation_requires_all_differences_to_be_resolved_before_close()
    {
        var reconciliation = PaymentReconciliation.Import(Guid.NewGuid(), "settlement-1", "import://source", new byte[32], "Asia/Amman", new DateOnly(2026, 12, 17), "JOD", 10m, DateTime.UtcNow);
        reconciliation.AddLine(null, "provider-tx-1", 10m, null, PaymentReconciliationMatchStatus.MissingInSystem);
        Assert.Throws<InvalidOperationException>(reconciliation.Close);
        var line = reconciliation.Lines.Single(); reconciliation.ResolveLine(line.Id, PaymentReconciliationResolutionStatus.AcceptedDifference, "تم التحقق");
        Assert.Equal(PaymentReconciliationStatus.Reviewed, reconciliation.Status);
        reconciliation.Close();
    }
}
