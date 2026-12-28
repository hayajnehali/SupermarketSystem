namespace Central.Application.Organization.Employees.DTOs;

/// <summary>كلمة السر المؤقتة بعد إعادة التعيين؛ تظهر هنا مرة واحدة فقط ولا يمكن استرجاعها.</summary>
public sealed record TemporaryPasswordResponse(string TemporaryPassword)
{
    // Records print every property; a password must never reach a log.
    public override string ToString() => nameof(TemporaryPasswordResponse);
}
