using Central.Api.Organization.Messages;
using Central.Api.Pricing.Messages;
using Central.Api.Procurement.Messages;
using Central.Api.ProductCatalog.Messages;
using Central.Api.Sales.Messages;
using Central.Api.Security.Authentication;
using Central.Api.Security.Permissions;
using Central.Api.Setup;
using Central.Application;
using Supermarket.Application.Shared.Results;
using Central.Infrastructure;
using Supermarket.Infrastructure.Shared.Api;
using Supermarket.Infrastructure.Shared.Localization;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddApiLocalization(typeof(ProductCatalogMessages), typeof(OrganizationMessages), typeof(ProcurementMessages), typeof(PricingMessages), typeof(SalesMessages));
builder.Services.AddApiConventions(DomainRejections.ToError);
builder.Services.AddSessionAuthentication();
builder.Services.AddBranchKeyAuthentication();
builder.Services.AddSignInRateLimit();
builder.Services.AddPermissionPolicies(CentralPermissions.Prefix, CentralPermissions.All);
builder.Services.AddCentralApplication();
builder.Services.AddCentralInfrastructure(builder.Configuration);

var app = builder.Build();

if (args is [DatabaseVersions.UpdateCommand, ..])
{
    await app.Services.UpdateDatabaseAsync();
    return;
}

await app.Services.EnsureDatabaseVersionAsync();

if (args is [InitialSetupCommand.Name, ..])
{
    Environment.ExitCode = await InitialSetupCommand.RunAsync(app.Services);
    return;
}

if (args is [PermissionSyncCommand.Name, ..])
{
    Environment.ExitCode = await PermissionSyncCommand.RunAsync(app.Services);
    return;
}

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
/// كلاس نقطة تشغيل واجهة النظام المركزي؛ يسجّل خدمات التطبيق والبنية التحتية ويهيّئ مسار معالجة طلبات HTTP.
/// </summary>
public partial class Program { }
