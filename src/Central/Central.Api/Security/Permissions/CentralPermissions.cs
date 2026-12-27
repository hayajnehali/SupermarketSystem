namespace Central.Api.Security.Permissions;

/// <summary>
/// صلاحيات Central.Api؛ لكل وحدة ملف خاص بها، وتُجمع هنا للتسجيل.
/// </summary>
public static partial class CentralPermissions
{
    public const string Prefix = "central.";

    public static IReadOnlyCollection<string> All => [.. ProductCatalog];
}
