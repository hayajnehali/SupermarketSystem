using Central.Domain.Organization.Roles;

namespace Central.Application.Organization.Roles;

/// <summary>
/// رموز الأدوار الأساسية المعتمدة في BRS-ORG-015.
/// </summary>
public static class SystemRoles
{
    public const string CentralAdmin = Role.CentralAdminCode;

    /// <summary>Role codes with their display names.</summary>
    public static readonly IReadOnlyList<(string Code, string Name)> All =
    [
        (CentralAdmin, "Central Admin"),
        ("BRANCH_MANAGER", "Branch Manager"),
        ("CASHIER", "Cashier"),
        ("INVENTORY_CLERK", "Inventory Clerk"),
        ("PRICING_CLERK", "Pricing Clerk")
    ];
}
