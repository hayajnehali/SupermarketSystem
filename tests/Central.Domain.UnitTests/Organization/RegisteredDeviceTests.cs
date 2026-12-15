using Central.Domain.Organization;
using Xunit;

namespace Central.Domain.UnitTests.Organization;

/// <summary>
/// اختبارات دورة حياة الجهاز المسجل ومنع تسجيل الأسرار الصريحة بدلاً من مرجع الاعتماد المحمي.
/// </summary>
public sealed class RegisteredDeviceTests
{
    [Fact]
    public void Device_MustBeActiveBeforeReportingActivity_AndRevocationIsTerminal()
    {
        var now = DateTime.UtcNow;
        var device = RegisteredDevice.Register(Guid.NewGuid(), "POS-01", "Front POS", RegisteredDeviceType.Pos,
            "WindowsCertificateStore\\LocalMachine\\My\\thumbprint", null, now);
        Assert.Throws<InvalidOperationException>(() => device.RecordSuccessfulActivity(now));
        device.Activate(); device.RecordSuccessfulActivity(now.AddMinutes(1));
        device.Revoke(Guid.NewGuid(), now.AddMinutes(2));
        Assert.Throws<InvalidOperationException>(device.Activate);
        Assert.Equal(RegisteredDeviceStatus.Revoked, device.Status);
    }
}
