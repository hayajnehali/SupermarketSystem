using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Exceptions;

namespace Central.Domain.Procurement;

/// <summary>
/// فحوص المدخلات المشتركة بين كيانات الموردين والمشتريات.
/// </summary>
internal static class ProcurementInput
{
    /// <summary>The highest value that an amount with three decimal places can be stored with.</summary>
    public const decimal MaxAmount = 999_999_999_999_999.999m;

    public static void Required(string value, int max, string name)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidInputException(ValidationMessageKeys.Required, "The value is required.", name);
        Optional(value, max, name);
    }
    public static void Optional(string? value, int max, string name)
    {
        if (value?.Length > max) throw new InvalidInputException(ValidationMessageKeys.TooLong, $"The value cannot exceed {max} characters.", name, max);
    }
    public static void Identity(Guid value, string name)
    {
        if (value == Guid.Empty) throw new InvalidInputException(ValidationMessageKeys.Required, "Identity cannot be empty.", name);
    }
    public static void Utc(DateTime value, string name)
    {
        if (value.Kind != DateTimeKind.Utc) throw new InvalidInputException(ValidationMessageKeys.NotUtc, "Timestamp must be UTC.", name);
    }
    /// <summary>A price, quantity or total that can be stored with three decimal places.</summary>
    public static void Amount(decimal value, string name)
    {
        if (value < 0) throw new InvalidInputException(ValidationMessageKeys.AtLeast, "The amount cannot be negative.", name, 0);
        if (value > MaxAmount) throw new InvalidInputException(ValidationMessageKeys.AtMost, "The amount is too large.", name, MaxAmount);
        if (decimal.Round(value, 3) != value) throw new InvalidInputException(ValidationMessageKeys.TooManyDecimals, "The amount cannot exceed three decimal places.", name, 3);
    }
    public static void Period(DateTime fromUtc, DateTime? toUtc)
    {
        Utc(fromUtc, nameof(fromUtc));
        if (toUtc is not { } end) return;
        Utc(end, nameof(toUtc));
        if (end <= fromUtc) throw new InvalidInputException(ValidationMessageKeys.EndBeforeStart, "The end of the period must be after its start.", nameof(toUtc));
    }
}
