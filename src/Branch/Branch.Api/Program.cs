var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddAuthorization();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

/// <summary>
/// يمثل نقطة دخول تطبيق Branch API، ويُتاح كنوع عام لتسهيل استضافة التطبيق واختباره باستخدام أدوات الاختبار.
/// </summary>
public partial class Program { }