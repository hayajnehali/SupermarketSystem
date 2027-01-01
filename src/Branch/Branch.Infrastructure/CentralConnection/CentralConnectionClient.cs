using System.Net;
using Branch.Application.CentralConnection;
using Branch.Application.Organization.Devices.Errors;
using Branch.Application.Organization.EmployeeSessions.Errors;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchAccess;
using Supermarket.Contracts.Integration.BranchOperations;
using Supermarket.Contracts.Integration.BranchReferenceData;
using Supermarket.Infrastructure.Shared.Http;

namespace Branch.Infrastructure.CentralConnection;

/// <summary>
/// طلبات الفرع إلى المركز؛ يحدد العنوان ومعنى كل رفض، والاتصال نفسه في ApiClient المشترك.
/// </summary>
internal sealed class CentralConnectionClient(ApiClient api) : ICentralConnection
{
    public Task<Result<BranchAccessSnapshotResponse>> GetAccessSnapshotAsync(
        BranchAccessSnapshotRequest request, CancellationToken cancellationToken)
        => SendAsync<BranchAccessSnapshotRequest, BranchAccessSnapshotResponse>(
            CentralEndpointsForBranch.GetEmployeesAndPermissions, request, cancellationToken);

    public Task<Result<DeviceActivationResponse>> ActivateDeviceAsync(
        DeviceActivationRequest request, CancellationToken cancellationToken)
        => SendAsync<DeviceActivationRequest, DeviceActivationResponse>(
            CentralEndpointsForBranch.ActivateDevice, request, cancellationToken);

    public Task<Result<EmployeeVerificationResponse>> VerifyEmployeeAsync(
        EmployeeVerificationRequest request, CancellationToken cancellationToken)
        => SendAsync<EmployeeVerificationRequest, EmployeeVerificationResponse>(
            CentralEndpointsForBranch.VerifyEmployeePassword, request, cancellationToken);

    public Task<Result<ChangesResponse<ProductContent>>> GetProductChangesAsync(
        ChangesRequest request, CancellationToken cancellationToken)
        => SendAsync<ChangesRequest, ChangesResponse<ProductContent>>(
            CentralEndpointsForBranch.GetChangedProducts, request, cancellationToken);

    public Task<Result<ChangesResponse<PriceVersionContent>>> GetPublishedPricesAsync(
        ChangesRequest request, CancellationToken cancellationToken)
        => SendAsync<ChangesRequest, ChangesResponse<PriceVersionContent>>(
            CentralEndpointsForBranch.GetPublishedPrices, request, cancellationToken);

    public Task<Result<ChangesResponse<PurchaseOrderContent>>> GetPurchaseOrderChangesAsync(
        ChangesRequest request, CancellationToken cancellationToken)
        => SendAsync<ChangesRequest, ChangesResponse<PurchaseOrderContent>>(
            CentralEndpointsForBranch.GetChangedPurchaseOrders, request, cancellationToken);

    public Task<Result<UploadResponse>> SendPurchaseReceiptsAsync(
        UploadRequest<PurchaseReceiptContent> request, CancellationToken cancellationToken)
        => SendAsync<UploadRequest<PurchaseReceiptContent>, UploadResponse>(
            CentralEndpointsForBranch.SendPurchaseReceipts, request, cancellationToken);

    public Task<Result<ChangesResponse<PurchaseReceiptDecisionContent>>> GetPurchaseReceiptDecisionChangesAsync(
        ChangesRequest request, CancellationToken cancellationToken)
        => SendAsync<ChangesRequest, ChangesResponse<PurchaseReceiptDecisionContent>>(
            CentralEndpointsForBranch.GetExcessQuantityDecisions, request, cancellationToken);

    public Task<Result<UploadResponse>> SendSalesInvoicesAsync(
        UploadRequest<SalesInvoiceContent> request, CancellationToken cancellationToken)
        => SendAsync<UploadRequest<SalesInvoiceContent>, UploadResponse>(
            CentralEndpointsForBranch.SendSalesInvoices, request, cancellationToken);

    public Task<Result<UploadResponse>> SendCashierShiftsAsync(
        UploadRequest<CashierShiftContent> request, CancellationToken cancellationToken)
        => SendAsync<UploadRequest<CashierShiftContent>, UploadResponse>(
            CentralEndpointsForBranch.SendCashierShifts, request, cancellationToken);

    private async Task<Result<TResponse>> SendAsync<TRequest, TResponse>(
        string endpoint, TRequest request, CancellationToken cancellationToken)
        where TResponse : class
    {
        var answer = await api.PostAsync<TRequest, TResponse>(
            CentralEndpointsForBranch.BasePath + endpoint, request, cancellationToken);
        return answer.IsSuccess
            ? Result<TResponse>.Success(answer.Data)
            : Result<TResponse>.Failure(ToError(answer.Failure));
    }

    private static Error ToError(ApiFailure failure) => failure switch
    {
        { Status: null or >= HttpStatusCode.InternalServerError } => CentralConnectionErrors.Unavailable,
        { Status: HttpStatusCode.TooManyRequests } => CentralConnectionErrors.TooManyAttempts,
        { Code: DeviceActivationErrorCodes.InvalidActivationCode } => DeviceErrors.InvalidActivationCode,
        { Code: { } code } when EmployeeSessionErrors.FromCentral(code) is { } rejection => rejection,
        // Every other rejection of the caller is about the branch key, not about the employee.
        { Status: HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden } => CentralConnectionErrors.KeyRejected,
        _ => CentralConnectionErrors.Refused(failure.Code ?? failure.Status.ToString()!)
    };
}
