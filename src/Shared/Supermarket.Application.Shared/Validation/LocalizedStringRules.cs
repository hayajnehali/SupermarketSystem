using Supermarket.Domain.Shared.ValueObjects;
using FluentValidation;
using Supermarket.BuildingBlocks.Results;

namespace Supermarket.Application.Shared.Validation;

/// <summary>
/// قاعدة طول النص متعدد اللغات، مشتركة بين كل الوحدات.
/// </summary>
public static class LocalizedStringRules
{
    public static IRuleBuilderOptions<T, LocalizedString?> MaxLengthPerLanguage<T>(
        this IRuleBuilder<T, LocalizedString?> rule, int maxLength)
        => rule
            .Must(x => x is null || (x.Arabic.Length <= maxLength && x.English.Length <= maxLength))
            .WithMessageKey(ValidationMessageKeys.TextTooLong, $"Each language value cannot exceed {maxLength} characters.", maxLength);
}
