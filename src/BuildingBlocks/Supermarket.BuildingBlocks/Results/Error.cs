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
/// خطأ متوقع بفئة ورمز ثابت، مع اسم حقل الإدخال عند وجوده. الوصف إنجليزي ومخصص للسجلات؛ ما يراه المستخدم يُترجم عند حدود API.
/// </summary>
public sealed record Error(ErrorType Type, string Code, string Description, string? Field = null)
{
    /// <summary>The code shared by every input error; <see cref="Field"/> tells them apart.</summary>
    public const string ValidationCode = "Validation";

    /// <summary>Selects the translated message. It is the code itself, except for input errors, which share one code.</summary>
    public string MessageKey { get; private init; } = Code;

    /// <summary>The values that the translated message shows, in order.</summary>
    public IReadOnlyList<object> Arguments { get; private init; } = [];

    public static Error Validation(
        string messageKey, string description, string? field, params IReadOnlyList<object> arguments)
        => new(ErrorType.Validation, ValidationCode, description, field) { MessageKey = messageKey, Arguments = arguments };

    public static Error Unauthorized(string code, string description) => new(ErrorType.Unauthorized, code, description);

    public static Error Forbidden(string code, string description) => new(ErrorType.Forbidden, code, description);

    public static Error NotFound(string code, string description) => new(ErrorType.NotFound, code, description);

    public static Error Conflict(string code, string description, params IReadOnlyList<object> arguments)
        => new(ErrorType.Conflict, code, description) { Arguments = arguments };
}
