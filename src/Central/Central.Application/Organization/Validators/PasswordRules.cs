using FluentValidation;

namespace Central.Application.Organization.Validators;

/// <summary>
/// حدّ إدخال كلمة السر المشترك؛ الطول الأقصى يمنع إرهاق الخادم بحساب بصمة نص ضخم.
/// </summary>
internal static class PasswordRules
{
    public static IRuleBuilderOptions<T, string> IsPasswordInput<T>(this IRuleBuilder<T, string> rule)
        => rule.NotEmpty().MaximumLength(128);
}
