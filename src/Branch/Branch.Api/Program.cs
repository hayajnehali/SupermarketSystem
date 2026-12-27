using Branch.Infrastructure;
using Supermarket.Infrastructure.Shared.Api;
using Supermarket.Infrastructure.Shared.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddApiConventions();
builder.Services.AddAuthorization();
builder.Services.AddBranchInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseApiErrorResponses();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.EnsureEndpointsDeclareAuthorization();

app.Run();

/// <summary>
/// كلاس نقطة تشغيل واجهة الفرع؛ يهيّئ خدمات HTTP والاعتماديات الوسيطة ثم يشغّل تطبيق الفرع.
/// </summary>
public partial class Program { }
