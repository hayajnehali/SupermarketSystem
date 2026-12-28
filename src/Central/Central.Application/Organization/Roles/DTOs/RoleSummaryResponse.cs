namespace Central.Application.Organization.Roles.DTOs;

/// <summary>ملخص الدور؛ الاسم المعروض يترجمه العميل من الرمز.</summary>
public sealed record RoleSummaryResponse(Guid Id, string RoleCode, string Name, bool IsActive, int PermissionCount);
