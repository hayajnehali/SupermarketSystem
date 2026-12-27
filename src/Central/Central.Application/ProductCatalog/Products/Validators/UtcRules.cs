using Supermarket.BuildingBlocks.Results;
using FluentValidation;
using Central.Application.Validation;

namespace Central.Application.ProductCatalog.Products.Validators;

/// <summary>
/// قاعدة التوقيت UTC المشتركة بين طلبات الفترات المؤرخة للمنتج.
/// </summary>
internal static class UtcRules
{
    private const string Message = "Timestamp must be UTC.";

    public static IRuleBuilderOptions<T, DateTime> MustBeUtc<T>(this IRuleBuilder<T, DateTime> rule)
        => rule.Must(x => x.Kind == DateTimeKind.Utc).WithMessageKey(ValidationMessageKeys.NotUtc, Message);

    public static IRuleBuilderOptions<T, DateTime?> MustBeUtc<T>(this IRuleBuilder<T, DateTime?> rule)
        => rule.Must(x => x is null || x.Value.Kind == DateTimeKind.Utc).WithMessageKey(ValidationMessageKeys.NotUtc, Message);
}
