using FluentValidation;

namespace Supermarket.Application.Shared.Validation;

/// <summary>
/// يعطي القاعدة المخصصة مفتاح رسالتها المترجمة والقيم التي تظهر فيها.
/// </summary>
public static class ValidationMessageExtensions
{
    /// <param name="rule">The rule to describe.</param>
    /// <param name="messageKey">The key of the translated message.</param>
    /// <param name="englishText">The text for logs.</param>
    /// <param name="arguments">The values that the translated message shows, in order.</param>
    public static IRuleBuilderOptions<T, TProperty> WithMessageKey<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule, string messageKey, string englishText, params object[] arguments)
        => rule.WithErrorCode(messageKey).WithMessage(englishText).WithState(_ => arguments);
}
