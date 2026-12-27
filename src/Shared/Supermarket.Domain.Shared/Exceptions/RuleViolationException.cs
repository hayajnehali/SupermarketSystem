namespace Supermarket.Domain.Shared.Exceptions;

/// <summary>
/// رفض عملية تخالف قاعدة عمل أو حالة الكيان، برمز ثابت تُترجم رسالته عند حدود API؛ نص الرسالة هنا إنجليزي ومخصص للسجلات.
/// </summary>
public sealed class RuleViolationException(string code, string message, params IReadOnlyList<object> arguments)
    : InvalidOperationException(message)
{
    public string Code { get; } = code;

    /// <summary>The values that the translated message shows, in order.</summary>
    public IReadOnlyList<object> Arguments { get; } = arguments;
}
