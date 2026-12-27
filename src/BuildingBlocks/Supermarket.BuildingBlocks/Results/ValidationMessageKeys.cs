namespace Supermarket.BuildingBlocks.Results;

/// <summary>
/// مفاتيح رسائل الإدخال العامة التي لا تخص وحدة بعينها؛ نصوصها في SharedMessages.
/// </summary>
public static class ValidationMessageKeys
{
    public const string AtLeast = "Validation.AtLeast";
    public const string AtMost = "Validation.AtMost";
    public const string BodyRequired = "Validation.BodyRequired";
    public const string EndBeforeStart = "Validation.EndBeforeStart";
    public const string GreaterThan = "Validation.GreaterThan";
    public const string InvalidValue = "Validation.InvalidValue";
    public const string NotUtc = "Validation.NotUtc";
    public const string OutOfRange = "Validation.OutOfRange";
    public const string Required = "Validation.Required";
    public const string SurroundingWhitespace = "Validation.SurroundingWhitespace";
    public const string TextTooLong = "Validation.TextTooLong";
    public const string TooLong = "Validation.TooLong";
    public const string TooManyDecimals = "Validation.TooManyDecimals";
}
