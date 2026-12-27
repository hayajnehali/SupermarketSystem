namespace Supermarket.BuildingBlocks.Errors;

/// <summary>
/// يبلّغ أن قاعدة البيانات رفضت الحفظ بسبب تعديل متزامن أو قيمة مكررة أو مرجع غير صالح، برمز ثابت ودون كشف تفاصيل قاعدة البيانات.
/// </summary>
public sealed class PersistenceConflictException(string code, string message, Exception innerException)
    : Exception(message, innerException)
{
    public const string ConcurrentChange = "Persistence.ConcurrentChange";
    public const string DuplicateValue = "Persistence.DuplicateValue";
    public const string InvalidReference = "Persistence.InvalidReference";

    public string Code { get; } = code;
}
