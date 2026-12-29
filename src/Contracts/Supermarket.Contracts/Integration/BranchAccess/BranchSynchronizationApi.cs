namespace Supermarket.Contracts.Integration.BranchAccess;

/// <summary>
/// عناوين نقاط المزامنة وطريقة إرسال مفتاح الفرع؛ يستخدمها المركز لاستقبال الطلب والفرع لإرساله، فلا يختلفان.
/// </summary>
/// <remarks>These are constants and not settings, because both sides must change them together.</remarks>
public static class BranchSynchronizationApi
{
    /// <summary>The scheme of the Authorization header that carries the branch key.</summary>
    public const string KeyScheme = "BranchKey";

    public const string AccessSnapshot = "access-snapshot";
    public const string DeviceActivations = "device-activations";
    public const string EmployeeVerifications = "employee-verifications";
    public const string ProductChanges = "product-changes";
    public const string PurchaseOrderChanges = "purchase-order-changes";

    /// <summary>The address of the controller below the address of Central; it ends with a slash, so that the names above follow it.</summary>
    public const string BasePath = "api/BranchSynchronization/";
}
