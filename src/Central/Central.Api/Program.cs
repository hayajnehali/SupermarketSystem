using Central.Application;
using Central.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddAuthorization();
builder.Services.AddProblemDetails();
builder.Services.AddCentralApplication();
builder.Services.AddCentralInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

/// <summary>
/// كلاس نقطة تشغيل واجهة النظام المركزي؛ يسجّل خدمات التطبيق والبنية التحتية ويهيّئ مسار معالجة طلبات HTTP.
/// </summary>
public partial class Program { }
