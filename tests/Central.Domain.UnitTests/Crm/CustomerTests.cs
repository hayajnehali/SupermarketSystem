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
        Assert.Throws<InvalidOperationException>(() => customer.VerifyPhone("+962790000001", DateTime.UtcNow));
        customer.VerifyPhone("+962790000000", DateTime.UtcNow);
        Assert.Equal(CustomerStatus.Active, customer.Status);
    }
}
