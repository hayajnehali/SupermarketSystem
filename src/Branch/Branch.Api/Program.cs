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
/// كلاس نقطة تشغيل واجهة الفرع؛ يهيّئ خدمات HTTP والاعتماديات الوسيطة ثم يشغّل تطبيق الفرع.
/// </summary>
public partial class Program { }