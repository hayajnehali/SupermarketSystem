using FluentValidation;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Pos;

/// <summary>
/// القاعدة المشتركة لكل مبلغ نقدي يُدخله الموظف: مطلوب، ولا يتجاوز الحد وثلاث منازل.
/// </summary>
internal static class CashAmountRules
{
    private const decimal MaxAmount = 999_999_999.999m;
    private const int Decimals = 3;

    /// <summary>A missing amount is refused, because reading it as zero would hide a mistake.</summary>
    public static IRuleBuilderOptions<T, decimal?> IsCashAmount<T>(this IRuleBuilder<T, decimal?> rule)
        => rule.NotNull().LessThanOrEqualTo(MaxAmount)
            .Must(x => x is null || decimal.Round(x.Value, Decimals) == x)
            .WithMessageKey(ValidationMessageKeys.TooManyDecimals, "The amount has too many decimals.", Decimals);
}
