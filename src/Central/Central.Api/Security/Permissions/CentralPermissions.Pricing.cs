namespace Central.Api.Security.Permissions;

/// <summary>
/// صلاحيات وحدة الأسعار.
/// </summary>
public static partial class CentralPermissions
{
    private static readonly string[] Pricing = [Prices.View, Prices.Create, Prices.Approve];

    // Create also covers changing a draft; Approve also covers publishing, because it is what the branches receive.
    public static class Prices
    {
        public const string View = Prefix + "prices.view";
        public const string Create = Prefix + "prices.create";
        public const string Approve = Prefix + "prices.approve";
    }
}
