using Supermarket.BuildingBlocks.Errors;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Exceptions;

namespace Supermarket.Application.Shared.Results;

/// <summary>
/// يحوّل رفض Domain إلى خطأ متوقع؛ الرفض الذي لا يحمل رمزاً بعد يأخذ رسالة عامة ويُكتب نصه في السجل.
/// </summary>
public static class DomainRejections
{
    /// <summary>A rejected value; the message key is general when the exception carries no code.</summary>
    public static Error ToError(ArgumentException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        var text = exception.MessageWithoutParameter();
        return exception is InvalidInputException coded
            ? Error.Validation(coded.Code, text, field: null, coded.Arguments)
            : Error.Validation(Error.ValidationCode, text, field: null);
    }

    internal static Error ToError(InvalidOperationException exception, string ruleCode)
        => exception is RuleViolationException coded
            ? Error.Conflict(coded.Code, coded.Message, coded.Arguments)
            : Error.Conflict(ruleCode, exception.Message);
}
