using Branch.Infrastructure.Persistence;
using Central.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.VisualBasic.FileIO;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Time;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// يقارن أعمدة جداول EF المعرّفة حالياً بسجلات الحقول الفيزيائية المعتمدة لكل قاعدة.
/// </summary>
public sealed class PersistenceModelFieldParityTests
{
    [Fact]
    public void Mapped_Tables_Should_Match_Approved_Fields()
    {
        var clock = new TestClock();
        using var central = new CentralDbContext(
            new DbContextOptionsBuilder<CentralDbContext>().UseSqlServer("Server=localhost;Database=ModelOnly;Integrated Security=True;TrustServerCertificate=True").Options,
            new TestActor(), clock);
        using var branch = new BranchDbContext(
            new DbContextOptionsBuilder<BranchDbContext>().UseSqlServer("Server=localhost;Database=ModelOnly;Integrated Security=True;TrustServerCertificate=True").Options,
            clock);

        var root = FindRepositoryRoot();
        var errors = Compare(central.Model.GetRelationalModel(), Path.Combine(root, "docs", "technical-design", "approval-packages", "central-column-source-register.csv"), "Central")
            .Concat(Compare(branch.Model.GetRelationalModel(), Path.Combine(root, "docs", "technical-design", "approval-packages", "branch-column-source-register.csv"), "Branch"))
            .ToArray();
        Assert.True(errors.Length == 0, string.Join(Environment.NewLine, errors));
    }

    private static IEnumerable<string> Compare(IRelationalModel model, string registerPath, string host)
    {
        var mappedTables = model.Tables.Select(t => $"{t.Schema}.{t.Name}").ToHashSet(StringComparer.OrdinalIgnoreCase);
        var fields = new Dictionary<string, Dictionary<string, (string Type, bool Nullable)>>(StringComparer.OrdinalIgnoreCase);
        using (var csv = new TextFieldParser(registerPath))
        {
            csv.SetDelimiters(",");
            csv.HasFieldsEnclosedInQuotes = true;
            csv.ReadFields();
            while (!csv.EndOfData)
            {
                var row = csv.ReadFields()!;
                if (!mappedTables.Contains(row[0])) continue;
                // TD-32L describes the Central projection for these tables; Branch uses TD-18.
                if (host == "Branch" && row[1].Contains("B authoritative", StringComparison.OrdinalIgnoreCase)
                    && row[6].StartsWith("32l-", StringComparison.OrdinalIgnoreCase)
                    && row[0] is "inventory.InventoryBatches" or "inventory.InventoryBalances") continue;
                if (!fields.TryGetValue(row[0], out var table))
                    fields[row[0]] = table = new(StringComparer.OrdinalIgnoreCase);
                // Physical collation is configured separately from the SQL store type in EF.
                var storeType = row[3].Split(" COLLATE ", StringSplitOptions.TrimEntries)[0];
                var definition = (storeType, row[4].Equals("Yes", StringComparison.OrdinalIgnoreCase));
                if (table.TryGetValue(row[2], out var previous) && previous != definition)
                    throw new InvalidDataException($"Conflicting approved definitions for {row[0]}.{row[2]}.");
                table[row[2]] = definition;
            }
        }

        foreach (var table in model.Tables)
        {
            var name = $"{table.Schema}.{table.Name}";
            if (!fields.TryGetValue(name, out var expected))
            {
                yield return $"{host} {name}: table absent from approved register";
                continue;
            }
            var actual = table.Columns.ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);
            foreach (var (column, definition) in expected)
            {
                if (!actual.TryGetValue(column, out var mapped))
                    yield return $"{host} {name}.{column}: missing";
                else if (!mapped.StoreType.Equals(definition.Type, StringComparison.OrdinalIgnoreCase) || mapped.IsNullable != definition.Nullable)
                    yield return $"{host} {name}.{column}: {mapped.StoreType}, nullable={mapped.IsNullable}; expected {definition.Type}, nullable={definition.Nullable}";
            }
            foreach (var column in actual.Keys.Where(x => !expected.ContainsKey(x)))
                yield return $"{host} {name}.{column}: not in approved register";
        }
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "SupermarketSystem.sln"))) return directory.FullName;
        throw new DirectoryNotFoundException("Repository root not found.");
    }

    /// <summary>
    /// يوفر وقتاً ثابتاً لبناء نموذج التخزين دون اتصال بقاعدة البيانات.
    /// </summary>
    private sealed class TestClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UnixEpoch;
    }

    /// <summary>
    /// يوفر هوية اختبار لبناء نموذج التخزين المركزي.
    /// </summary>
    private sealed class TestActor : ICurrentActor
    {
        public Guid? UserId => Guid.Empty;
        public Guid? EmployeeId => null;
        public Guid? BranchId => null;
        public string? DeviceId => null;
        public bool IsAuthenticated => false;
    }
}
