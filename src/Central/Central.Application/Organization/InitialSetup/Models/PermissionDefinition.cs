namespace Central.Application.Organization.InitialSetup.Models;

/// <summary>A permission the API enforces, in the form it is stored.</summary>
public sealed record PermissionDefinition(string Code, string Module, string Resource, string Action);
