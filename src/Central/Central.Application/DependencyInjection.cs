using Central.Application.Organization.BranchAccess.Services;
using Central.Application.Organization.BranchConnections.Services;
using Central.Application.Organization.Branches.Requests;
using Central.Application.Organization.Branches.Services;
using Central.Application.Organization.Branches.Validators;
using Central.Application.Organization.EmployeeAccounts.Requests;
using Central.Application.Organization.EmployeeAccounts.Services;
using Central.Application.Organization.EmployeeAccounts.Validators;
using Central.Application.Organization.Employees.Requests;
using Central.Application.Organization.Employees.Services;
using Central.Application.Organization.Employees.Validators;
using Central.Application.Organization.EmployeeSessions.Requests;
using Central.Application.Organization.EmployeeSessions.Services;
using Central.Application.Organization.EmployeeSessions.Validators;
using Central.Application.Organization.InitialSetup.Requests;
using Central.Application.Organization.InitialSetup.Services;
using Central.Application.Organization.InitialSetup.Validators;
using Central.Application.Organization.Permissions.Services;
using Central.Application.Organization.RegisteredDevices.Requests;
using Central.Application.Organization.RegisteredDevices.Services;
using Central.Application.Organization.RegisteredDevices.Validators;
using Central.Application.Organization.Roles.Requests;
using Central.Application.Organization.Roles.Services;
using Central.Application.Organization.Roles.Validators;
using Central.Application.Pricing.PriceVersions.Requests;
using Central.Application.Pricing.PriceVersions.Services;
using Central.Application.Pricing.PriceVersions.Validators;
using Central.Application.Procurement.BranchPurchaseReceipts.Requests;
using Central.Application.Procurement.BranchPurchaseReceipts.Services;
using Central.Application.Procurement.BranchPurchaseReceipts.Validators;
using Central.Application.Procurement.PurchaseOrders.Requests;
using Central.Application.Procurement.PurchaseOrders.Services;
using Central.Application.Procurement.PurchaseOrders.Validators;
using Central.Application.Procurement.Suppliers.Requests;
using Central.Application.Procurement.Suppliers.Services;
using Central.Application.Procurement.Suppliers.Validators;
using Central.Application.ProductCatalog.Brands.Requests;
using Central.Application.ProductCatalog.Brands.Services;
using Central.Application.ProductCatalog.Brands.Validators;
using Central.Application.ProductCatalog.Countries.Requests;
using Central.Application.ProductCatalog.Countries.Services;
using Central.Application.ProductCatalog.Countries.Validators;
using Central.Application.ProductCatalog.ProductCategories.Requests;
using Central.Application.ProductCatalog.ProductCategories.Services;
using Central.Application.ProductCatalog.ProductCategories.Validators;
using Central.Application.ProductCatalog.Products.Requests;
using Central.Application.ProductCatalog.Products.Services;
using Central.Application.ProductCatalog.Products.Validators;
using Supermarket.Application.Shared.Validation;
using Central.Application.Sales.BranchCashierShifts.Requests;
using Central.Application.Sales.BranchCashierShifts.Services;
using Central.Application.Sales.BranchCashierShifts.Validators;
using Central.Application.Sales.BranchSalesInvoices.Requests;
using Central.Application.Sales.BranchSalesInvoices.Services;
using Central.Application.Sales.BranchSalesInvoices.Validators;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Supermarket.Contracts.Integration.BranchAccess;

namespace Central.Application;

/// <summary>
/// يجمع تسجيل خدمات طبقة Application الخاصة بالنظام المركزي في حاوية Dependency Injection.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddCentralApplication(this IServiceCollection services)
    {
        // Validators keep English text for logs; users see the messages that the API translates (TD-57).
        ValidatorOptions.Global.LanguageManager.Enabled = false;

        services.AddScoped<ProductService>();
        services.AddScoped<ProductCategoryService>();
        services.AddScoped<BrandService>();
        services.AddScoped<CountryService>();
        services.AddScoped<SignInVerification>();
        services.AddScoped<EmployeeSessionService>();
        services.AddScoped<EmployeeAccountService>();
        services.AddScoped<InitialSetupService>();
        services.AddScoped<PermissionSyncService>();
        services.AddScoped<RoleService>();
        services.AddScoped<BranchService>();
        services.AddScoped<EmployeeService>();
        services.AddScoped<EmployeeStatusService>();
        services.AddScoped<EmployeeAccessService>();
        services.AddScoped<SupplierService>();
        services.AddScoped<SupplierProductService>();
        services.AddScoped<PurchaseOrderService>();
        services.AddScoped<BranchPurchaseReceiptUploadService>();
        services.AddScoped<ExcessDecisionService>();
        services.AddScoped<BranchSalesInvoiceUploadService>();
        services.AddScoped<InvoiceIssueService>();
        services.AddScoped<BranchCashierShiftUploadService>();
        services.AddScoped<CashDifferenceReviewService>();
        services.AddScoped<PriceVersionService>();
        services.AddScoped<BranchConnectionService>();
        services.AddScoped<RegisteredDeviceService>();
        services.AddScoped<BranchAccessService>();
        services.AddScoped<BranchSignInService>();
        services.AddScoped<AdministratorGuard>();
        services.AddScoped<SessionRevocation>();

        services.AddScoped<RequestValidator>();
        services.AddScoped<IValidator<CreateProductRequest>, CreateProductRequestValidator>();
        services.AddScoped<IValidator<UpdateProductRequest>, UpdateProductRequestValidator>();
        services.AddScoped<IValidator<ProductUnitRequest>, ProductUnitRequestValidator>();
        services.AddScoped<IValidator<ProductBarcodeRequest>, ProductBarcodeRequestValidator>();
        services.AddScoped<IValidator<ProductUnitConversionRequest>, ProductUnitConversionRequestValidator>();
        services.AddScoped<IValidator<ProductComponentRequest>, ProductComponentRequestValidator>();
        services.AddScoped<IValidator<EndEffectivePeriodRequest>, EndEffectivePeriodRequestValidator>();
        services.AddScoped<IValidator<CreateProductCategoryRequest>, CreateProductCategoryRequestValidator>();
        services.AddScoped<IValidator<UpdateProductCategoryRequest>, UpdateProductCategoryRequestValidator>();
        services.AddScoped<IValidator<CreateBrandRequest>, CreateBrandRequestValidator>();
        services.AddScoped<IValidator<UpdateBrandRequest>, UpdateBrandRequestValidator>();
        services.AddScoped<IValidator<CreateCountryRequest>, CreateCountryRequestValidator>();
        services.AddScoped<IValidator<UpdateCountryRequest>, UpdateCountryRequestValidator>();
        services.AddScoped<IValidator<SignInRequest>, SignInRequestValidator>();
        services.AddScoped<IValidator<ActiveBranchRequest>, ActiveBranchRequestValidator>();
        services.AddScoped<IValidator<ChangePasswordRequest>, ChangePasswordRequestValidator>();
        services.AddScoped<IValidator<InitialSetupRequest>, InitialSetupRequestValidator>();
        services.AddScoped<IValidator<CreateBranchRequest>, CreateBranchRequestValidator>();
        services.AddScoped<IValidator<UpdateBranchRequest>, UpdateBranchRequestValidator>();
        services.AddScoped<IValidator<RolePermissionsRequest>, RolePermissionsRequestValidator>();
        services.AddScoped<IValidator<CreateEmployeeRequest>, CreateEmployeeRequestValidator>();
        services.AddScoped<IValidator<UpdateEmployeeRequest>, UpdateEmployeeRequestValidator>();
        services.AddScoped<IValidator<BranchAssignmentRequest>, BranchAssignmentRequestValidator>();
        services.AddScoped<IValidator<RegisterDeviceRequest>, RegisterDeviceRequestValidator>();
        services.AddScoped<IValidator<DeviceActivationRequest>, DeviceActivationRequestValidator>();
        services.AddScoped<IValidator<EmployeeRoleRequest>, EmployeeRoleRequestValidator>();
        services.AddScoped<IValidator<PermissionDecisionRequest>, PermissionDecisionRequestValidator>();
        services.AddScoped<IValidator<EndEmploymentRequest>, EndEmploymentRequestValidator>();
        services.AddScoped<IValidator<PurchaseOrderLineRequest>, PurchaseOrderLineRequestValidator>();
        services.AddScoped<IValidator<CreatePurchaseOrderRequest>, CreatePurchaseOrderRequestValidator>();
        services.AddScoped<IValidator<UpdatePurchaseOrderRequest>, UpdatePurchaseOrderRequestValidator>();
        services.AddScoped<IValidator<PurchaseOrderAmendmentRequest>, PurchaseOrderAmendmentRequestValidator>();
        services.AddScoped<IValidator<PurchaseOrderCancellationRequest>, PurchaseOrderCancellationRequestValidator>();
        services.AddScoped<IValidator<ExcessDecisionRequest>, ExcessDecisionRequestValidator>();
        services.AddScoped<IValidator<ExcessDecisionLineRequest>, ExcessDecisionLineRequestValidator>();
        services.AddScoped<IValidator<PriceVersionRequest>, PriceVersionRequestValidator>();
        services.AddScoped<IValidator<ProductPriceRequest>, ProductPriceRequestValidator>();
        services.AddScoped<IValidator<CreateSupplierRequest>, CreateSupplierRequestValidator>();
        services.AddScoped<IValidator<UpdateSupplierRequest>, UpdateSupplierRequestValidator>();
        services.AddScoped<IValidator<SupplierSuspensionRequest>, SupplierSuspensionRequestValidator>();
        services.AddScoped<IValidator<SupplierContactRequest>, SupplierContactRequestValidator>();
        services.AddScoped<IValidator<SupplierProductPriceRequest>, SupplierProductPriceRequestValidator>();
        services.AddScoped<IValidator<EndSupplierProductPriceRequest>, EndSupplierProductPriceRequestValidator>();
        services.AddScoped<IValidator<SupplierProductIdentifierRequest>, SupplierProductIdentifierRequestValidator>();
        services.AddScoped<IValidator<SupplierReturnTermsRequest>, SupplierReturnTermsRequestValidator>();

        services.AddScoped<IValidator<InvoiceIssueResolutionRequest>, InvoiceIssueResolutionRequestValidator>();
        services.AddScoped<IValidator<CashReviewNoteRequest>, CashReviewNoteRequestValidator>();
        return services;
    }
}
