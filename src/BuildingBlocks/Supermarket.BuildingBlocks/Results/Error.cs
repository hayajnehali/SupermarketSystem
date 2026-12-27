namespace Supermarket.BuildingBlocks.Results;

/// <summary>
/// فئة الخطأ المتوقع؛ تحدد طبقة API حالة HTTP المقابلة لها.
/// </summary>
public enum ErrorType
{
    Validation,
    NotFound,
    Unauthorized,
    Forbidden,
    Conflict,
    Unexpected
}

/// <summary>
/// خطأ متوقع بفئة ورمز ثابت ووصف آمن للعرض، مع اسم حقل الإدخال عند وجوده.
/// </summary>
public sealed record Error(ErrorType Type, string Code, string Description, string? Field = null)
{
    /// <summary>The code shared by every input error; <see cref="Field"/> tells them apart.</summary>
    public const string ValidationCode = "Validation";

    public static Error Validation(string description, string? field = null)
        => new(ErrorType.Validation, ValidationCode, description, field);

    public static Error NotFound(string code, string description) => new(ErrorType.NotFound, code, description);

    public static Error Conflict(string code, string description) => new(ErrorType.Conflict, code, description);
}
