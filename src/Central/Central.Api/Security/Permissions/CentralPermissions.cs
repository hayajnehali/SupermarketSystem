namespace Central.Api.Security.Permissions;

/// <summary>
/// صلاحيات Central.Api؛ لكل وحدة ملف خاص بها، وتُجمع هنا للتسجيل.
/// </summary>
public static partial class CentralPermissions
{
    public const string Prefix = "central.";

    /// <summary>Permission names by the module code stored with them.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyCollection<string>> ByModule => new Dictionary<string, IReadOnlyCollection<string>>
    {
        ["organization"] = Organization,
        ["pricing"] = Pricing,
        ["procurement"] = Procurement,
        ["product-catalog"] = ProductCatalog,
        ["sales"] = Sales
    };

    public static IReadOnlyCollection<string> All => [.. ByModule.Values.SelectMany(x => x)];
}
