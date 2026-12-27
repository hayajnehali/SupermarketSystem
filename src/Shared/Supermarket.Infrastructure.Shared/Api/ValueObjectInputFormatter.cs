using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Supermarket.Infrastructure.Shared.Api;

/// <summary>
/// يقرأ JSON كالمعتاد، ويحوّل رفض كائن القيمة لمدخلاته أثناء القراءة إلى خطأ تحقق 400.
/// </summary>
/// <remarks>
/// Value object constructors run inside the serializer, before any Application Service can translate their rejection.
/// </remarks>
internal sealed class ValueObjectInputFormatter(JsonOptions options, ILogger<SystemTextJsonInputFormatter> logger)
    : SystemTextJsonInputFormatter(options, logger)
{
    public override async Task<InputFormatterResult> ReadAsync(InputFormatterContext context)
    {
        try
        {
            return await base.ReadAsync(context);
        }
        catch (ArgumentException exception)
        {
            context.ModelState.TryAddModelError(exception.ParamName ?? string.Empty, exception.Message);
            return await InputFormatterResult.FailureAsync();
        }
    }
}

/// <summary>
/// يستبدل قارئ JSON الافتراضي بالقارئ الذي يفهم رفض كائنات القيمة.
/// </summary>
internal sealed class ValueObjectInputFormatterSetup(
    IOptions<JsonOptions> json, ILogger<SystemTextJsonInputFormatter> logger) : IPostConfigureOptions<MvcOptions>
{
    public void PostConfigure(string? name, MvcOptions options)
    {
        options.InputFormatters.RemoveType<SystemTextJsonInputFormatter>();
        options.InputFormatters.Insert(0, new ValueObjectInputFormatter(json.Value, logger));
    }
}
