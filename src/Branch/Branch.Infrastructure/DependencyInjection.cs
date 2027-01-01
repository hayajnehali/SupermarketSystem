using System.Net.Http.Headers;
using Branch.Application.Abstractions;
using Branch.Application.CentralConnection;
using Branch.Application.Inventory.InventoryBalances.Repositories;
using Branch.Application.Inventory.InventoryBatches.Repositories;
using Branch.Application.Inventory.InventoryMovements.ReadServices;
using Branch.Application.Inventory.InventoryMovements.Repositories;
using Branch.Application.Inventory.InventoryQuarantines.ReadServices;
using Branch.Application.Inventory.InventoryQuarantines.Repositories;
using Branch.Application.Inventory.Stock.ReadServices;
using Branch.Application.Inventory.Warehouses.ReadServices;
using Branch.Application.Inventory.Warehouses.Repositories;
using Branch.Application.Organization.AccessSnapshots.Repositories;
using Branch.Application.Organization.BranchClocks.Repositories;
using Branch.Application.Organization.EmployeeSessions.ReadServices;
using Branch.Application.Organization.EmployeeSessions.Repositories;
using Branch.Application.Organization.OfflineCredentials.Repositories;
using Branch.Application.Organization.OfflineCredentials.Verification;
using Branch.Application.Pos.Payments.PaymentTransactions.Repositories;
using Branch.Application.Pos.Sales.InvoiceSequences.Repositories;
using Branch.Application.Pos.Sales.SalesInvoices.ReadServices;
using Branch.Application.Pos.Sales.SalesInvoices.Repositories;
using Branch.Application.Pos.Shifts.CashierShifts.ReadServices;
using Branch.Application.Pos.Shifts.CashierShifts.Repositories;
using Branch.Application.Pricing.BranchPriceVersions.Repositories;
using Branch.Application.Procurement.BranchPurchaseOrders.ReadServices;
using Branch.Application.Procurement.BranchPurchaseOrders.Repositories;
using Branch.Application.Procurement.PurchaseReceipts.ReadServices;
using Branch.Application.Procurement.PurchaseReceipts.Repositories;
using Branch.Application.ProductCatalog.BranchProducts.ReadServices;
using Branch.Application.ProductCatalog.BranchProducts.Repositories;
using Branch.Application.Synchronization.SyncCheckpoints.Repositories;
using Branch.Application.Synchronization.SyncRejections.Repositories;
using Branch.Infrastructure.CentralConnection;
using Branch.Infrastructure.Inventory.InventoryBalances.Repositories;
using Branch.Infrastructure.Inventory.InventoryBatches.Repositories;
using Branch.Infrastructure.Inventory.InventoryMovements.ReadServices;
using Branch.Infrastructure.Inventory.InventoryMovements.Repositories;
using Branch.Infrastructure.Inventory.InventoryQuarantines.ReadServices;
using Branch.Infrastructure.Inventory.InventoryQuarantines.Repositories;
using Branch.Infrastructure.Inventory.Stock.ReadServices;
using Branch.Infrastructure.Inventory.Warehouses.ReadServices;
using Branch.Infrastructure.Inventory.Warehouses.Repositories;
using Branch.Infrastructure.Organization.AccessSnapshots.Repositories;
using Branch.Infrastructure.Organization.BranchClocks.Repositories;
using Branch.Infrastructure.Organization.EmployeeSessions.ReadServices;
using Branch.Infrastructure.Organization.EmployeeSessions.Repositories;
using Branch.Infrastructure.Organization.OfflineCredentials.Repositories;
using Branch.Infrastructure.Organization.OfflineCredentials.Verification;
using Branch.Infrastructure.Persistence;
using Branch.Infrastructure.Pos.Payments.PaymentTransactions.Repositories;
using Branch.Infrastructure.Pos.Sales.InvoiceSequences.Repositories;
using Branch.Infrastructure.Pos.Sales.SalesInvoices.ReadServices;
using Branch.Infrastructure.Pos.Sales.SalesInvoices.Repositories;
using Branch.Infrastructure.Pos.Shifts.CashierShifts.ReadServices;
using Branch.Infrastructure.Pos.Shifts.CashierShifts.Repositories;
using Branch.Infrastructure.Pricing.BranchPriceVersions.Repositories;
using Branch.Infrastructure.Procurement.BranchPurchaseOrders.ReadServices;
using Branch.Infrastructure.Procurement.BranchPurchaseOrders.Repositories;
using Branch.Infrastructure.Procurement.PurchaseReceipts.ReadServices;
using Branch.Infrastructure.Procurement.PurchaseReceipts.Repositories;
using Branch.Infrastructure.ProductCatalog.BranchProducts.ReadServices;
using Branch.Infrastructure.ProductCatalog.BranchProducts.Repositories;
using Branch.Infrastructure.Synchronization.SyncCheckpoints.Repositories;
using Branch.Infrastructure.Synchronization.SyncRejections.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Contracts.Integration.BranchAccess;
using Supermarket.Infrastructure.Shared.Configuration;
using Supermarket.Infrastructure.Shared.Execution;
using Supermarket.Infrastructure.Shared.Http;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure;

/// <summary>
/// يجمع تسجيل خدمات البنية التحتية للفرع، بما فيها DbContext وسياق المستخدم الحالي والساعة.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddBranchInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetRequiredConnectionString("BranchDatabase");

        services.AddHttpContextAccessor();
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<ICurrentActor, HttpCurrentActor>();

        services.AddDbContext<BranchDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IBranchUnitOfWork>(provider => provider.GetRequiredService<BranchDbContext>());

        // One scoped BaseRepository per aggregate type. All instances resolve the same scoped DbContext.
        services.AddScoped<DbContext>(provider => provider.GetRequiredService<BranchDbContext>());
        services.AddScoped(typeof(IBaseRepository<>), typeof(BaseRepository<>));
        services.AddScoped<IBranchAccessSnapshotRepository, BranchAccessSnapshotRepository>();
        services.AddScoped<IBranchEmployeeSessionRepository, BranchEmployeeSessionRepository>();
        services.AddScoped<IOfflineCredentialRepository, OfflineCredentialRepository>();
        services.AddScoped<IBranchClockRepository, BranchClockRepository>();
        services.AddScoped<IEmployeeSessionReadService, EmployeeSessionReadService>();
        services.AddScoped<ISyncCheckpointRepository, SyncCheckpointRepository>();
        services.AddScoped<ISyncRejectionRepository, SyncRejectionRepository>();
        services.AddScoped<IBranchProductRepository, BranchProductRepository>();
        services.AddScoped<IBranchProductReadService, BranchProductReadService>();
        services.AddScoped<IBranchPriceVersionRepository, BranchPriceVersionRepository>();
        services.AddScoped<IBranchPurchaseOrderRepository, BranchPurchaseOrderRepository>();
        services.AddScoped<IBranchPurchaseOrderReadService, BranchPurchaseOrderReadService>();
        services.AddScoped<IWarehouseRepository, WarehouseRepository>();
        services.AddScoped<IWarehouseReadService, WarehouseReadService>();
        services.AddScoped<IInventoryBatchRepository, InventoryBatchRepository>();
        services.AddScoped<IInventoryBalanceRepository, InventoryBalanceRepository>();
        services.AddScoped<IInventoryMovementRepository, InventoryMovementRepository>();
        services.AddScoped<IInventoryMovementReadService, InventoryMovementReadService>();
        services.AddScoped<IInventoryQuarantineRepository, InventoryQuarantineRepository>();
        services.AddScoped<IInventoryQuarantineReadService, InventoryQuarantineReadService>();
        services.AddScoped<IStockReadService, StockReadService>();
        services.AddScoped<IPurchaseReceiptRepository, PurchaseReceiptRepository>();
        services.AddScoped<IPurchaseReceiptReadService, PurchaseReceiptReadService>();
        services.AddScoped<IPurchaseReceiptChangeReadService, PurchaseReceiptChangeReadService>();
        services.AddScoped<ICashierShiftRepository, CashierShiftRepository>();
        services.AddScoped<ICashierShiftReadService, CashierShiftReadService>();
        services.AddScoped<IInvoiceSequenceRepository, InvoiceSequenceRepository>();
        services.AddScoped<IPaymentTransactionRepository, PaymentTransactionRepository>();
        services.AddScoped<ISalesInvoiceRepository, SalesInvoiceRepository>();
        services.AddScoped<ISalesInvoiceReadService, SalesInvoiceReadService>();
        services.AddScoped<ISalesInvoiceChangeReadService, SalesInvoiceChangeReadService>();
        services.AddScoped<ICashierShiftChangeReadService, CashierShiftChangeReadService>();

        services.AddOptions<OfflineSignInOptions>()
            .Bind(configuration.GetSection(OfflineSignInOptions.Section))
            .Validate(x => !string.IsNullOrWhiteSpace(x.KeyName), "OfflineSignIn:KeyName is missing.")
            .Validate(x => Enum.IsDefined(x.KeyStorage), "OfflineSignIn:KeyStorage must be Windows or Tpm.");
        // One instance, because it keeps the keys open.
        services.AddSingleton<IOfflinePasswordVerifier, OfflinePasswordVerifier>();

        services.AddOptions<CentralConnectionOptions>()
            .Bind(configuration.GetSection(CentralConnectionOptions.Section))
            .Validate(x => x.HasSafeAddress, "CentralConnection:BaseAddress must be an https address.")
            .Validate(x => !string.IsNullOrWhiteSpace(x.BranchKey), "CentralConnection:BranchKey is missing. Issue a key in Central and store it as a secret.")
            .Validate(x => x.Timeout > TimeSpan.Zero, "CentralConnection:Timeout must be greater than zero.");
        services.AddHttpClient<ApiClient>((provider, http) =>
        {
            var central = provider.GetRequiredService<IOptions<CentralConnectionOptions>>().Value;
            http.BaseAddress = central.BaseAddress;
            http.Timeout = central.Timeout;
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(CentralEndpointsForBranch.KeyScheme, central.BranchKey);
        });
        services.AddScoped<ICentralConnection, CentralConnectionClient>();

        return services;
    }
}
