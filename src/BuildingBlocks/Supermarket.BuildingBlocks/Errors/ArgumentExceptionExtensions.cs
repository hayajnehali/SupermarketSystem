namespace Supermarket.BuildingBlocks.Errors;

/// <summary>
/// يستخرج من رفض القيمة رسالة صالحة للعرض، دون اسم المتغير الذي تضيفه .NET في نهايتها.
/// </summary>
public static class ArgumentExceptionExtensions
{
    public static string MessageWithoutParameter(this ArgumentException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        var suffix = exception.Message.LastIndexOf($" (Parameter '{exception.ParamName}')", StringComparison.Ordinal);
        return suffix < 0 ? exception.Message : exception.Message[..suffix];
    }
}
