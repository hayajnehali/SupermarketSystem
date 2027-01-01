namespace Branch.Api.Security.Permissions;

/// <summary>
/// صلاحيات Branch.Api؛ لكل وحدة ملف خاص بها. يمنحها المركز، فيجب أن يوجد كل اسم أيضاً في BranchPermissionNames في Central.Api.
/// </summary>
public static partial class BranchPermissions
{
    public const string Prefix = "branch.";

    public static IReadOnlyCollection<string> All => [.. ProductCatalog, .. Procurement, .. Inventory, .. Pos];
}
