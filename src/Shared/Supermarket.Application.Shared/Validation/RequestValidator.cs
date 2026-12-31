using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.DependencyInjection;
using Supermarket.BuildingBlocks.Results;

namespace Supermarket.Application.Shared.Validation;

/// <summary>
/// نقطة واحدة للتحقق من مدخلات أي Request؛ تجد الـ Validator المسجّل لنوعه وتحوّل الرفض إلى Result برمز رسالة ثابت.
/// </summary>
public sealed class RequestValidator(IServiceProvider services)
{
    // FluentValidation names its own rules; custom rules carry their message key through WithMessageKey.
    private static readonly Dictionary<string, string> BuiltInRules = new(StringComparer.Ordinal)
    {
        ["NotNullValidator"] = ValidationMessageKeys.Required,
        ["NotEmptyValidator"] = ValidationMessageKeys.Required,
        ["MaximumLengthValidator"] = ValidationMessageKeys.TooLong,
        ["EnumValidator"] = ValidationMessageKeys.InvalidValue,
        ["NotEqualValidator"] = ValidationMessageKeys.InvalidValue,
        ["GreaterThanValidator"] = ValidationMessageKeys.GreaterThan,
        ["GreaterThanOrEqualValidator"] = ValidationMessageKeys.AtLeast,
        ["LessThanOrEqualValidator"] = ValidationMessageKeys.AtMost
    };

    /// <summary>Throws InvalidOperationException when no validator is registered for the request type.</summary>
    public async Task<Result> CheckAsync<T>(T request, CancellationToken cancellationToken)
    {
        var validation = await services.GetRequiredService<IValidator<T>>().ValidateAsync(request, cancellationToken);
        return validation.IsValid ? Result.Success() : Result.Failure([.. validation.Errors.Select(ToError)]);
    }

    private static Error ToError(ValidationFailure failure)
        => BuiltInRules.TryGetValue(failure.ErrorCode, out var messageKey)
            ? Error.Validation(messageKey, failure.ErrorMessage, failure.PropertyName, GetLimitArguments(failure))
            : Error.Validation(failure.ErrorCode, failure.ErrorMessage, failure.PropertyName,
                failure.CustomState as object[] ?? []);

    private static object[] GetLimitArguments(ValidationFailure failure)
        => failure.FormattedMessagePlaceholderValues.TryGetValue("MaxLength", out var limit)
            || failure.FormattedMessagePlaceholderValues.TryGetValue("ComparisonValue", out limit)
                ? [limit]
                : [];
}
