using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Api;
using Supermarket.Infrastructure.Shared.Localization;

namespace Supermarket.Infrastructure.Shared.Api;

/// <summary>
/// يحوّل رفض كائن القيمة إلى خطأ برمز ثابت؛ يقدّمه المضيف لأن هذا المشروع لا يعتمد على Domain.
/// </summary>
public delegate Error InputRejectionDescriber(ArgumentException exception);

/// <summary>
/// يقرأ JSON كالمعتاد، ويحوّل رفض كائن القيمة لمدخلاته أثناء القراءة إلى خطأ تحقق 400.
/// </summary>
/// <remarks>
/// Value object constructors run inside the serializer, before any Application Service can translate their rejection.
/// </remarks>
internal sealed class ValueObjectInputFormatter(
    JsonOptions options, ILogger<SystemTextJsonInputFormatter> logger, InputRejectionDescriber describe)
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
            var error = describe(exception);
            var message = context.HttpContext.RequestServices.GetRequiredService<ApiMessages>()
                .FindOrGeneral(error.MessageKey, error.Arguments, ApiErrorCodes.Validation, error.Description);
            context.ModelState.TryAddModelError(exception.ParamName ?? string.Empty, message);
            return await InputFormatterResult.FailureAsync();
        }
    }
}

/// <summary>
/// يستبدل قارئ JSON الافتراضي بالقارئ الذي يفهم رفض كائنات القيمة.
/// </summary>
internal sealed class ValueObjectInputFormatterSetup(
    IOptions<JsonOptions> json, ILogger<SystemTextJsonInputFormatter> logger, InputRejectionDescriber describe) : IPostConfigureOptions<MvcOptions>
{
    public void PostConfigure(string? name, MvcOptions options)
    {
        options.InputFormatters.RemoveType<SystemTextJsonInputFormatter>();
        options.InputFormatters.Insert(0, new ValueObjectInputFormatter(json.Value, logger, describe));
    }
}
