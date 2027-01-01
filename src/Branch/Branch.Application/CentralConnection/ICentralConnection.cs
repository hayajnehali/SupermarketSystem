using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchAccess;
using Supermarket.Contracts.Integration.BranchOperations;
using Supermarket.Contracts.Integration.BranchReferenceData;

namespace Branch.Application.CentralConnection;

/// <summary>
/// The requests that the branch sends to Central. The branch key identifies the branch in all of them.
/// An expected failure is a result, so that the branch keeps working without Central.
/// </summary>
public interface ICentralConnection
{
    Task<Result<BranchAccessSnapshotResponse>> GetAccessSnapshotAsync(
        BranchAccessSnapshotRequest request, CancellationToken cancellationToken);

    Task<Result<DeviceActivationResponse>> ActivateDeviceAsync(
        DeviceActivationRequest request, CancellationToken cancellationToken);

    /// <summary>Checks the password in Central. The branch never stores or logs it.</summary>
    Task<Result<EmployeeVerificationResponse>> VerifyEmployeeAsync(
        EmployeeVerificationRequest request, CancellationToken cancellationToken);

    /// <summary>The products that changed after the known sequence, one page at a time.</summary>
    Task<Result<ChangesResponse<ProductContent>>> GetProductChangesAsync(
        ChangesRequest request, CancellationToken cancellationToken);

    /// <summary>The price lists that were published after the known sequence, one page at a time.</summary>
    Task<Result<ChangesResponse<PriceVersionContent>>> GetPublishedPricesAsync(
        ChangesRequest request, CancellationToken cancellationToken);

    /// <summary>The approved orders of this branch that changed after the known sequence, one page at a time.</summary>
    Task<Result<ChangesResponse<PurchaseOrderContent>>> GetPurchaseOrderChangesAsync(
        ChangesRequest request, CancellationToken cancellationToken);

    /// <summary>Sends receipts of this branch; Central answers after it stored them.</summary>
    Task<Result<UploadResponse>> SendPurchaseReceiptsAsync(
        UploadRequest<PurchaseReceiptContent> request, CancellationToken cancellationToken);

    /// <summary>The decisions on excess quantities that changed after the known sequence, one page at a time.</summary>
    Task<Result<ChangesResponse<PurchaseReceiptDecisionContent>>> GetPurchaseReceiptDecisionChangesAsync(
        ChangesRequest request, CancellationToken cancellationToken);

    /// <summary>Sends completed invoices of this branch; Central answers after it stored them.</summary>
    Task<Result<UploadResponse>> SendSalesInvoicesAsync(
        UploadRequest<SalesInvoiceContent> request, CancellationToken cancellationToken);

    /// <summary>Sends counted shifts of this branch; Central answers after it stored them.</summary>
    Task<Result<UploadResponse>> SendCashierShiftsAsync(
        UploadRequest<CashierShiftContent> request, CancellationToken cancellationToken);
}
