using Central.Domain.Operations;
using Central.Domain.Operations.Expenses;
using Central.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Time;
using Xunit;

namespace Central.SqlServer.IntegrationTests.Operations;

/// <summary>
/// يتحقق من استرجاع فئات المصروف وإيداعات النقد وأسطرها في SQL Server المعزول.
/// </summary>
public sealed class OperationsPersistenceSqlServerTests
{
    [Fact]
    public async Task Expense_Category_And_Cash_Deposit_Should_Roundtrip()
    {
        var connection = Environment.GetEnvironmentVariable("SUPERMARKET_SQLSERVER_TEST_CONNECTION");
        Assert.False(string.IsNullOrWhiteSpace(connection));
        var isolated = new SqlConnectionStringBuilder(connection) { InitialCatalog = $"SupermarketOperationsTests_{Guid.NewGuid():N}" }.ConnectionString;
        var options = new DbContextOptionsBuilder<CentralDbContext>().UseSqlServer(isolated).Options;
        var actor = new TestActor();
        await using var db = new CentralDbContext(options, actor, new TestClock());
        try
        {
            await db.Database.EnsureCreatedAsync();
            var category = ExpenseCategory.Create("SUPPLIES", "Supplies", 1);
            var branch = Guid.NewGuid();
            var deposit = CashDeposit.Create("DEP-001", branch, new DateOnly(2026, 12, 20), 20m);
            deposit.AddLine(branch, Guid.NewGuid(), Guid.NewGuid(), 20m, 20m, Guid.NewGuid());
            deposit.Receive(20m, actor.UserId!.Value, DateTime.UtcNow);
            deposit.Bank("BANK-001");
            db.Set<ExpenseCategory>().Add(category);
            db.Set<CashDeposit>().Add(deposit);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            Assert.Equal("SUPPLIES", (await db.Set<ExpenseCategory>().SingleAsync(x => x.Id == category.Id)).CategoryCode);
            var stored = await db.Set<CashDeposit>().Include(x => x.Lines).SingleAsync(x => x.Id == deposit.Id);
            Assert.Equal("BANK-001", stored.BankReference);
            Assert.Equal(20m, Assert.Single(stored.Lines).IncludedAmount);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    /// <summary>
    /// يوفّر هوية اختبار لسجل التدقيق.
    /// </summary>
    private sealed class TestActor : ICurrentActor
    {
        public Guid? UserId { get; } = Guid.NewGuid();
        public Guid? EmployeeId => null;
        public Guid? BranchId => null;
        public string? DeviceId => null;
        public bool IsAuthenticated => true;
    }

    /// <summary>
    /// يوفّر وقت الاختبار بتوقيت UTC.
    /// </summary>
    private sealed class TestClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}
