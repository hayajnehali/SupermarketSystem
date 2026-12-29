using Branch.Api.Organization.Messages;
using Branch.Api.Procurement.Messages;
using Branch.Api.ProductCatalog.Messages;
using Branch.Api.Security;
using Branch.Api.Security.Permissions;
using Branch.Application;
using Branch.Infrastructure;
using Supermarket.BuildingBlocks.Errors;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Api;
using Supermarket.Infrastructure.Shared.Localization;
using Supermarket.Infrastructure.Shared.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddApiLocalization(typeof(BranchOrganizationMessages), typeof(BranchProductCatalogMessages), typeof(BranchProcurementMessages));
// No Branch request carries a Domain value object yet, so a rejected value has only the general message.
builder.Services.AddApiConventions(exception =>
    Error.Validation(Error.ValidationCode, exception.MessageWithoutParameter(), exception.ParamName));
builder.Services.AddDeviceActivationRateLimit();
builder.Services.AddSignInRateLimit();
builder.Services.AddSessionAuthentication();
builder.Services.AddPermissionPolicies(BranchPermissions.Prefix, BranchPermissions.All);
builder.Services.AddBranchApplication();
builder.Services.AddBranchInfrastructure(builder.Configuration);

var app = builder.Build();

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

app.Run();

/// <summary>
/// كلاس نقطة تشغيل واجهة الفرع؛ يهيّئ خدمات HTTP والاعتماديات الوسيطة ثم يشغّل تطبيق الفرع.
/// </summary>
public partial class Program { }
