namespace Central.Application.Organization.Employees.DTOs;

/// <summary>الموظف الجديد وكلمة سره المؤقتة؛ تظهر هنا مرة واحدة فقط ولا يمكن استرجاعها.</summary>
public sealed record EmployeeAccountCreatedResponse(Guid Id, string UserName, string TemporaryPassword)
{
    // Records print every property; a password must never reach a log.
    public override string ToString() => nameof(EmployeeAccountCreatedResponse);
}
