using Supermarket.Domain.Shared.Entities;

namespace Branch.Domain.Pos.Sales.InvoiceSequences;

/// <summary>
/// جذر عدّاد فواتير الفرع لسنة عمل محلية واحدة؛ يبدأ كل سنة من 1، ويُحفظ مع الفاتورة في معاملة واحدة فلا يتكرر رقم.
/// </summary>
public sealed class InvoiceSequence : AggregateRoot
{
    private InvoiceSequence() { }
    public int SequenceYear { get; private set; }
    public long LastIssuedNumber { get; private set; }

    public static InvoiceSequence StartYear(int year)
        => year is >= 2000 and <= 9999 ? new() { SequenceYear = year } : throw new ArgumentOutOfRangeException(nameof(year));

    public long IssueNextNumber() => LastIssuedNumber = checked(LastIssuedNumber + 1);
}
