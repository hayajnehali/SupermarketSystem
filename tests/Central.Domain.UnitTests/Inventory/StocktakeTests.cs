using Central.Domain.Inventory;
using Xunit;

namespace Central.Domain.UnitTests.Inventory;

/// <summary>
/// اختبارات بوابة تجميد الفرع وتثبيت الكميات المتوقعة ودورة إغلاق الجرد.
/// </summary>
public sealed class StocktakeTests
{
    [Fact]
    public void Stocktake_CannotStartCountingWithoutCompleteFreezeEvidence()
    {
        var now = DateTime.UtcNow;
        var stocktake = Stocktake.Create(Guid.NewGuid(), "ST-1", StocktakeType.Full, Guid.NewGuid(), now);
        stocktake.AddScopeLine(Guid.NewGuid(), null, Guid.NewGuid());
        stocktake.RequestFreeze(now);
        Assert.Throws<InvalidOperationException>(() => stocktake.ConfirmBranchFreeze(new Dictionary<Guid, decimal>(), now));
        var line = Assert.Single(stocktake.ScopeLines);
        stocktake.ConfirmBranchFreeze(new Dictionary<Guid, decimal> { [line.Id] = 12m }, now);
        stocktake.AwaitClosure();
        stocktake.Close(now);
        Assert.Equal(StocktakeStatus.Closed, stocktake.Status);
        Assert.Equal(12m, line.ExpectedQuantitySnapshot);
    }
}
