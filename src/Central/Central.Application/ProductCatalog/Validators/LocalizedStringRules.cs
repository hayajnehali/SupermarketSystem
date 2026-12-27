using Supermarket.Domain.Shared.ValueObjects;
using FluentValidation;
using Central.Application.Validation;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.ProductCatalog.Validators;

/// <summary>
/// قاعدة طول النص متعدد اللغات، مشتركة بين Validators الكتالوج.
/// </summary>
internal static class LocalizedStringRules
{
    public static IRuleBuilderOptions<T, LocalizedString?> MaxLengthPerLanguage<T>(
        this IRuleBuilder<T, LocalizedString?> rule, int maxLength)
        => rule
            .Must(x => x is null || (x.Arabic.Length <= maxLength && x.English.Length <= maxLength))
            .WithMessageKey(ValidationMessageKeys.TextTooLong, $"Each language value cannot exceed {maxLength} characters.", maxLength);
}
