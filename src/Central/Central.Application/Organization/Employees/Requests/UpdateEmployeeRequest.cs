namespace Central.Application.Organization.Employees.Requests;

/// <summary>Replaces the contact details of an employee.</summary>
public sealed record UpdateEmployeeRequest(string FullName, string? Phone = null, string? Email = null);
