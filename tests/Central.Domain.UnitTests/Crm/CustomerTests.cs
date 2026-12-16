using Central.Domain.Crm;
using Xunit;

namespace Central.Domain.UnitTests.Crm;

/// <summary>
/// اختبارات منع تفعيل حساب العميل قبل التحقق من رقم الهاتف.
/// </summary>
public sealed class CustomerTests
{
    [Fact]
    public void Customer_CannotBecomeActiveUntilTheSamePhoneIsVerified()
    {
        var customer = Customer.Create(Guid.NewGuid(), "CUS-1", "Customer", "+962790000000", DateTime.UtcNow);
        Assert.Equal(CustomerStatus.PendingVerification, customer.Status);
        var now = DateTime.UtcNow;
        Assert.Throws<InvalidOperationException>(() => customer.IssuePhoneVerification("+962790000001", new byte[] { 1, 2 }, null, now, now.AddMinutes(5)));
        var verification = customer.IssuePhoneVerification("+962790000000", new byte[] { 1, 2, 3 }, "otp-provider-1", now, now.AddMinutes(5));
        customer.CompletePhoneVerification(verification.Id, now.AddMinutes(1));
        Assert.Equal(CustomerStatus.Active, customer.Status);
        Assert.Equal(CustomerPhoneVerificationStatus.Verified, Assert.Single(customer.GetPhoneVerifications()).Status);
    }

    [Fact]
    public void PhoneVerification_StoresOnlyHashAndRejectsExpiryAndReuse()
    {
        var issued = DateTime.UtcNow;
        var customer = Customer.Create(Guid.NewGuid(), "CUS-2", "Customer", "+962790000001", issued);
        var hash = new byte[] { 10, 20, 30 };
        var verification = customer.IssuePhoneVerification(customer.NormalizedPhone, hash, null, issued, issued.AddMinutes(5));
        hash[0] = 0;
        Assert.Equal(new byte[] { 10, 20, 30 }, verification.OtpHash);
        Assert.Throws<InvalidOperationException>(() => customer.CompletePhoneVerification(verification.Id, issued.AddMinutes(5)));
        customer.RecordPhoneVerificationFailure(verification.Id);
        Assert.Equal(1, verification.AttemptCount);
        customer.ExpirePhoneVerification(verification.Id, issued.AddMinutes(5));
        Assert.Equal(CustomerPhoneVerificationStatus.Expired, verification.Status);
        Assert.Throws<InvalidOperationException>(() => customer.CompletePhoneVerification(verification.Id, issued.AddMinutes(1)));
    }
}
