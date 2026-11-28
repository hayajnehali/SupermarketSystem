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
/// يمثل نقطة دخول تطبيق Central API، ويُتاح كنوع عام لتسهيل استضافة التطبيق واختباره باستخدام أدوات الاختبار.
/// </summary>
public partial class Program { }
