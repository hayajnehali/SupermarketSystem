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
        Assert.Throws<ArgumentException>(() => stocktake.ConfirmBranchFreeze(new Dictionary<Guid, decimal>(), now));
        var line = Assert.Single(stocktake.ScopeLines);
        stocktake.AddBatchSnapshot(line.Id, Guid.NewGuid(), Guid.NewGuid(), 12m, 0m, 0m, 0m,
            1m, StocktakeBatchStatusSnapshot.Active, null, new byte[8], now);
        stocktake.ConfirmBranchFreeze(new Dictionary<Guid, decimal> { [line.Id] = 12m }, now);
        var employeeId = Guid.NewGuid();
        var assignment = stocktake.AssignEmployee(employeeId, null, now, Guid.NewGuid());
        stocktake.RecordCount(line.Id, assignment.Id, 12m, line.ProductUnitId, 1m, null, 12m,
            employeeId, now, null, Guid.NewGuid());
        stocktake.AwaitClosure();
        stocktake.Close(now);
        Assert.Equal(StocktakeStatus.Closed, stocktake.Status);
        Assert.Equal(12m, line.ExpectedQuantitySnapshot);
    }

    [Fact]
    public void Stocktake_CountingRequiresAssignedEmployeeAndRecountsPreserveConversionEvidence()
    {
        var now = DateTime.UtcNow;
        var employeeId = Guid.NewGuid();
        var baseUnitId = Guid.NewGuid();
        var enteredUnitId = Guid.NewGuid();
        var scopeProductId = Guid.NewGuid();
        var stocktake = Stocktake.Create(Guid.NewGuid(), "ST-2", StocktakeType.Full, Guid.NewGuid(), now);
        stocktake.AddScopeLine(scopeProductId, null, baseUnitId);
        stocktake.RequestFreeze(now);
        var scope = Assert.Single(stocktake.ScopeLines);
        stocktake.AddBatchSnapshot(scope.Id, Guid.NewGuid(), Guid.NewGuid(), 10m, 0m, 0m, 0m,
            1m, StocktakeBatchStatusSnapshot.Active, null, new byte[8], now);
        stocktake.ConfirmBranchFreeze(new Dictionary<Guid, decimal> { [scope.Id] = 10m }, now);

        var assignment = stocktake.AssignEmployee(employeeId, scope.Id, now, Guid.NewGuid());
        Assert.Throws<InvalidOperationException>(() => stocktake.RecordCount(scope.Id, assignment.Id, 4m,
            baseUnitId, 1m, null, 4m, Guid.NewGuid(), now, null, Guid.NewGuid()));

        var effectiveFrom = now.AddDays(-1);
        var count = stocktake.RecordCount(scope.Id, assignment.Id, 2m, enteredUnitId, 2m, effectiveFrom,
            4m, employeeId, now, null, Guid.NewGuid());
        Assert.Equal((byte)1, count.CountSequence);
        Assert.Equal(StocktakeStatus.Recount, stocktake.Status);

        var recount = stocktake.RecordRecount(count.Id, assignment.Id, 5m, enteredUnitId, 2m, effectiveFrom,
            10m, employeeId, now.AddMinutes(1), null, Guid.NewGuid());
        Assert.Equal((byte)2, recount.RecountSequence);
        Assert.Equal(StocktakeStatus.Investigation, stocktake.Status);
        stocktake.BeginRecount();
        Assert.Throws<ArgumentException>(() => stocktake.RecordRecount(count.Id, assignment.Id, 6m, enteredUnitId, 2m,
            effectiveFrom, 12m, employeeId, now.AddMinutes(2), null, Guid.NewGuid()));
        var third = stocktake.RecordRecount(count.Id, assignment.Id, 6m, enteredUnitId, 2m, effectiveFrom,
            12m, employeeId, now.AddMinutes(2), "The counts differed", Guid.NewGuid());
        Assert.Equal((byte)3, third.RecountSequence);
        var variance = stocktake.OpenVarianceCase(scope.Id, StocktakeVarianceReasonCode.Other,
            "Count differs", "Investigated", now.AddMinutes(3));
        stocktake.DecideVariance(variance.Id, StocktakeVarianceDecisionType.ApproveAdjustment, 2m,
            "Verified batch loss", Guid.NewGuid(), now.AddMinutes(4), Guid.NewGuid());
        Assert.Equal(StocktakeVarianceCaseStatus.Resolved, Assert.Single(stocktake.GetVarianceCases()).Status);
        stocktake.AwaitClosure();
        stocktake.Close(now.AddMinutes(5));
        Assert.Equal(StocktakeStatus.Closed, stocktake.Status);
    }

    [Fact]
    public void Stocktake_RejectsIncorrectBaseUnitNormalizationAndDuplicateActiveAssignments()
    {
        var now = DateTime.UtcNow;
        var employeeId = Guid.NewGuid();
        var stocktake = Stocktake.Create(Guid.NewGuid(), "ST-3", StocktakeType.Full, Guid.NewGuid(), now);
        stocktake.AddScopeLine(Guid.NewGuid(), null, Guid.NewGuid());
        stocktake.RequestFreeze(now);
        var scope = Assert.Single(stocktake.ScopeLines);
        stocktake.AddBatchSnapshot(scope.Id, Guid.NewGuid(), Guid.NewGuid(), 1m, 0m, 0m, 0m,
            1m, StocktakeBatchStatusSnapshot.Active, null, new byte[8], now);
        stocktake.ConfirmBranchFreeze(new Dictionary<Guid, decimal> { [scope.Id] = 1m }, now);
        var assignment = stocktake.AssignEmployee(employeeId, null, now, Guid.NewGuid());
        Assert.Throws<InvalidOperationException>(() => stocktake.AssignEmployee(employeeId, null, now, Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() => stocktake.RecordCount(scope.Id, assignment.Id, 1m,
            scope.ProductUnitId, 1m, null, 2m, employeeId, now, null, Guid.NewGuid()));
    }
}
