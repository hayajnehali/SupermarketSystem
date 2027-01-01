using Branch.Application.Inventory.InventoryMovements.Services;
using Branch.Application.Inventory.InventoryQuarantines.Requests;
using Branch.Application.Inventory.InventoryQuarantines.Services;
using Branch.Application.Inventory.InventoryQuarantines.Validators;
using Branch.Application.Inventory.LocationTransfers.Requests;
using Branch.Application.Inventory.LocationTransfers.Services;
using Branch.Application.Inventory.LocationTransfers.Validators;
using Branch.Application.Inventory.OpeningStock.Requests;
using Branch.Application.Inventory.OpeningStock.Services;
using Branch.Application.Inventory.OpeningStock.Validators;
using Branch.Application.Inventory.Warehouses.Requests;
using Branch.Application.Inventory.Warehouses.Services;
using Branch.Application.Inventory.Warehouses.Validators;
using Branch.Application.Organization.AccessSnapshots.Services;
using Branch.Application.Organization.Devices.Services;
using Branch.Application.Organization.BranchClocks.Services;
using Branch.Application.Organization.EmployeeSessions.Services;
using Branch.Application.Organization.OfflineCredentials.Services;
using Branch.Application.Pos.Sales.SalesInvoices.Requests;
using Branch.Application.Pos.Sales.SalesInvoices.Services;
using Branch.Application.Pos.Sales.SalesInvoices.Validators;
using Branch.Application.Pos.Shifts.CashierShifts.Requests;
using Branch.Application.Pos.Shifts.CashierShifts.Services;
using Branch.Application.Pos.Shifts.CashierShifts.Validators;
using Branch.Application.Pricing.BranchPriceVersions.Services;
using Branch.Application.Procurement.BranchPurchaseOrders.Services;
using Branch.Application.Procurement.PurchaseReceipts.Requests;
using Branch.Application.Procurement.PurchaseReceipts.Services;
using Branch.Application.Procurement.PurchaseReceipts.Validators;
using Branch.Application.ProductCatalog.BranchProducts.Services;
using Branch.Application.Synchronization.SyncCheckpoints.Services;
using Branch.Application.Synchronization.SyncRejections.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Supermarket.Application.Shared.Validation;

namespace Branch.Application;

/// <summary>
/// يجمع تسجيل خدمات طبقة Application الخاصة بالفرع في حاوية Dependency Injection.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddBranchApplication(this IServiceCollection services)
    {
        services.AddScoped<AccessSnapshotService>();
        services.AddScoped<BranchCalendar>();
        services.AddScoped<DeviceActivationService>();
        services.AddScoped<BranchClockService>();
        services.AddScoped<OfflineSignInService>();
        services.AddScoped<EmployeeSessionService>();
        services.AddScoped<SyncRejectionRecorder>();
        services.AddScoped<CentralToBranchSync>();
        services.AddScoped<BranchToCentralSync>();
        services.AddScoped<BranchProductSyncService>();
        services.AddScoped<BranchPriceSyncService>();
        services.AddScoped<BranchPurchaseOrderSyncService>();

        services.AddScoped<InventoryMovementRecorder>();
        services.AddScoped<WarehouseService>();
        services.AddScoped<OpeningStockService>();
        services.AddScoped<LocationTransferService>();
        services.AddScoped<InventoryQuarantineService>();
        services.AddScoped<PurchaseReceiptService>();
        services.AddScoped<PurchaseReceiptSyncService>();
        services.AddScoped<CashierShiftService>();
        services.AddScoped<SalesInvoiceService>();
        services.AddScoped<SalesInvoiceSyncService>();
        services.AddScoped<CashierShiftSyncService>();

        services.AddScoped<RequestValidator>();
        services.AddScoped<IValidator<CreateWarehouseRequest>, CreateWarehouseRequestValidator>();
        services.AddScoped<IValidator<WarehouseLocationRequest>, WarehouseLocationRequestValidator>();
        services.AddScoped<IValidator<OpeningStockRequest>, OpeningStockRequestValidator>();
        services.AddScoped<IValidator<OpeningStockLineRequest>, OpeningStockLineRequestValidator>();
        services.AddScoped<IValidator<LocationTransferRequest>, LocationTransferRequestValidator>();
        services.AddScoped<IValidator<InventoryQuarantineRequest>, InventoryQuarantineRequestValidator>();
        services.AddScoped<IValidator<QuarantineReleaseRequest>, QuarantineReleaseRequestValidator>();
        services.AddScoped<IValidator<PurchaseReceiptRequest>, PurchaseReceiptRequestValidator>();
        services.AddScoped<IValidator<PurchaseReceiptLineRequest>, PurchaseReceiptLineRequestValidator>();
        services.AddScoped<IValidator<OpenShiftRequest>, OpenShiftRequestValidator>();
        services.AddScoped<IValidator<CashCountRequest>, CashCountRequestValidator>();
        services.AddScoped<IValidator<CashDifferenceReasonRequest>, CashDifferenceReasonRequestValidator>();
        services.AddScoped<IValidator<CashMovementRequest>, CashMovementRequestValidator>();
        services.AddScoped<IValidator<CashSaleRequest>, CashSaleRequestValidator>();
        services.AddScoped<IValidator<CashSaleLineRequest>, CashSaleLineRequestValidator>();
        return services;
    }
}
