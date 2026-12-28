namespace Central.Application.Organization.Permissions.DTOs;

/// <summary>صلاحية معرّفة في النظام؛ الاسم المعروض يترجمه العميل من الرمز.</summary>
public sealed record PermissionResponse(Guid Id, string PermissionCode, string ModuleCode, bool IsActive);
