using Branch.Api.Inventory.Messages;
using Branch.Api.Organization.Messages;
using Branch.Api.Pos.Messages;
using Branch.Api.Procurement.Messages;
using Branch.Api.ProductCatalog.Messages;
using Branch.Api.Security;
using Branch.Api.Security.Permissions;
using Branch.Application;
using Branch.Infrastructure;
using Supermarket.Application.Shared.Results;
using Supermarket.Infrastructure.Shared.Api;
using Supermarket.Infrastructure.Shared.Localization;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddApiLocalization(typeof(BranchOrganizationMessages), typeof(BranchProductCatalogMessages), typeof(BranchProcurementMessages), typeof(BranchInventoryMessages), typeof(BranchPosMessages));
builder.Services.AddApiConventions(DomainRejections.ToError);
builder.Services.AddDeviceActivationRateLimit();
builder.Services.AddSignInRateLimit();
builder.Services.AddSessionAuthentication();
builder.Services.AddPermissionPolicies(BranchPermissions.Prefix, BranchPermissions.All);
builder.Services.AddBranchApplication();
builder.Services.AddBranchInfrastructure(builder.Configuration);

var app = builder.Build();

if (args is [DatabaseVersions.UpdateCommand, ..])
{
    await app.Services.UpdateDatabaseAsync();
    return;
}

await app.Services.EnsureDatabaseVersionAsync();

app.UseApiLocalization();
app.UseApiErrorResponses();
app.UseHttpsRedirection();
app.UseCrossOriginProtection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseUtcTimestamps();
app.MapControllers();
app.EnsureEndpointsDeclareAuthorization();

await app.RunAsync();

/// <summary>
/// كلاس نقطة تشغيل واجهة الفرع؛ يهيّئ خدمات HTTP والاعتماديات الوسيطة ثم يشغّل تطبيق الفرع.
/// </summary>
public partial class Program { }
