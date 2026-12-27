namespace Supermarket.Domain.Shared.Exceptions;

/// <summary>
/// رفض قيمة مُدخلة برمز ثابت تُترجم رسالته عند حدود API؛ نص الرسالة هنا إنجليزي ومخصص للسجلات.
/// </summary>
public sealed class InvalidInputException(
    string code, string message, string? parameterName = null, params IReadOnlyList<object> arguments)
    : ArgumentException(message, parameterName)
{
    public string Code { get; } = code;

    /// <summary>The values that the translated message shows, in order.</summary>
    public IReadOnlyList<object> Arguments { get; } = arguments;
}
