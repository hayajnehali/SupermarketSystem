using Central.Api.Security.Permissions;
using Central.Application;
using Central.Infrastructure;
using Supermarket.Infrastructure.Shared.Api;
using Supermarket.Infrastructure.Shared.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddApiConventions();
builder.Services.AddPermissionPolicies(CentralPermissions.Prefix, CentralPermissions.All);
builder.Services.AddCentralApplication();
builder.Services.AddCentralInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseApiErrorResponses();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.EnsureEndpointsDeclareAuthorization();

app.Run();

/// <summary>
/// كلاس نقطة تشغيل واجهة النظام المركزي؛ يسجّل خدمات التطبيق والبنية التحتية ويهيّئ مسار معالجة طلبات HTTP.
/// </summary>
public partial class Program { }
