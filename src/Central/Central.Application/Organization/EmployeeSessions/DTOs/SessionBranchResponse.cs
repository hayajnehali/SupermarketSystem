using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Organization.EmployeeSessions.DTOs;

/// <summary>فرع يستطيع الموظف العمل فيه الآن.</summary>
public sealed record SessionBranchResponse(Guid Id, string BranchCode, LocalizedString Name);
