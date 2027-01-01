namespace Supermarket.Contracts.Integration.BranchAccess;

/// <summary>
/// عناوين المركز التي يطلبها الفرع، وطريقة إرسال مفتاحه؛ يستخدمها المركز لاستقبال الطلب والفرع لإرساله، فلا يختلفان.
/// </summary>
/// <remarks>These are constants and not settings, because both sides must change them together.</remarks>
public static class CentralEndpointsForBranch
{
    /// <summary>The scheme of the Authorization header that carries the branch key.</summary>
    public const string KeyScheme = "BranchKey";

    public const string GetEmployeesAndPermissions = "access-snapshot";
    public const string ActivateDevice = "device-activations";
    public const string VerifyEmployeePassword = "employee-verifications";
    public const string GetChangedProducts = "product-changes";
    public const string GetPublishedPrices = "price-changes";
    public const string GetChangedPurchaseOrders = "purchase-order-changes";
    public const string SendPurchaseReceipts = "purchase-receipts";
    public const string GetExcessQuantityDecisions = "purchase-receipt-decision-changes";
    public const string SendSalesInvoices = "sales-invoices";
    public const string SendCashierShifts = "cashier-shifts";

    /// <summary>The address of the controller below the address of Central; it ends with a slash, so that the names above follow it.</summary>
    public const string BasePath = "api/BranchSynchronization/";
}
