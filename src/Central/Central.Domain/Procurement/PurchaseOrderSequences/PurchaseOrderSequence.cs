using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;

namespace Central.Domain.Procurement.PurchaseOrderSequences;

/// <summary>
/// تسلسل أرقام أوامر الشراء لسنة واحدة؛ إصدار رقمين في اللحظة نفسها يتعارض عند الحفظ فلا يتكرر رقم ولا يضيع.
/// </summary>
public sealed class PurchaseOrderSequence : AggregateRoot
{
    private PurchaseOrderSequence() { }
    public int SequenceYear { get; private set; }
    public int LastIssuedNumber { get; private set; }

    public static PurchaseOrderSequence Create(int year)
    {
        if (year is < 2000 or > 9999)
            throw new InvalidInputException(ValidationMessageKeys.InvalidValue, "The order year is not valid.", nameof(year));
        return new PurchaseOrderSequence { SequenceYear = year };
    }

    /// <summary>Issues the next number, such as PO-2026-000001.</summary>
    public string IssueNext()
    {
        LastIssuedNumber = checked(LastIssuedNumber + 1);
        return $"PO-{SequenceYear}-{LastIssuedNumber:D6}";
    }
}
