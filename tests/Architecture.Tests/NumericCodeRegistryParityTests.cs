using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using Branch.Domain.Inventory.Reservations;
using Branch.Domain.Inventory.Stock;
using Branch.Domain.Inventory.Warehouses;
using Branch.Domain.Pos.Payments;
using Branch.Domain.Pos.Sales;
using Branch.Domain.Pos.Shifts;
using Central.Domain.ProductCatalog;
using Xunit;

namespace Architecture.Tests;

/// <summary>
/// يطابق القيم الرقمية الصريحة في سجل TD-34 مع أعضاء Enums الموجودة في Domain، ويمنع اختلاف القيم أو توسيع نطاق أكواد Branch دون اعتماد.
/// </summary>
public sealed class NumericCodeRegistryParityTests
{
    private static readonly string RepositoryRoot = FindRepositoryRoot();
    private static readonly string RegistryPath =
        Path.Combine(RepositoryRoot, "docs", "technical-design", "34-stable-numeric-code-registry.md");

    public static IEnumerable<object[]> RegistryMappings =>
    [
        ["ProductStatus", typeof(ProductStatus)],
        ["ProductUnitKind", typeof(ProductUnitKind)],
        ["Inventory LocationType", typeof(WarehouseLocationType)],
        ["Inventory BatchStatus", typeof(InventoryBatchStatus)],
        ["Inventory MovementType", typeof(InventoryMovementType)],
        ["StockReservationStatus", typeof(StockReservationStatus)],
        ["StockReservation ReleaseReason", typeof(StockReservationReleaseReason)],
        ["POS ShiftStatus", typeof(CashierShiftStatus)],
        ["CashDrawer TransactionType", typeof(CashDrawerTransactionType)],
        ["SuspendedStatus", typeof(SuspendedSaleStatus)],
        ["Sales InvoiceStatus", typeof(SalesInvoiceStatus)],
        ["SalesReturnStatus", typeof(SalesReturnStatus)],
        ["Payment TransactionStatus", typeof(PaymentTransactionStatus)],
        ["Branch PaymentSourceType", typeof(PaymentSourceType)],
        ["Branch PaymentConfirmationSource", typeof(PaymentConfirmationSource)]
    ];

    [Theory]
    [MemberData(nameof(RegistryMappings))]
    public void Domain_enum_must_match_the_exact_TD34_name_to_byte_mapping(
        string registryFamily,
        Type enumType)
    {
        Assert.True(enumType.IsEnum, $"{enumType.FullName} is not an enum.");
        Assert.Equal(typeof(byte), Enum.GetUnderlyingType(enumType));

        var expected = ReadRegistryMapping(registryFamily);
        var actual = Enum.GetNames(enumType)
            .ToDictionary(
                name => name,
                name => Convert.ToInt32(Enum.Parse(enumType, name), CultureInfo.InvariantCulture),
                StringComparer.Ordinal);

        Assert.Equal(actual.Count, actual.Values.Distinct().Count());
        Assert.Equal(
            expected.OrderBy(item => item.Key, StringComparer.Ordinal),
            actual.OrderBy(item => item.Key, StringComparer.Ordinal));
    }

    private static IReadOnlyDictionary<string, int> ReadRegistryMapping(string family)
    {
        Assert.True(File.Exists(RegistryPath), $"TD-34 registry was not found at {RegistryPath}.");

        var matchingRows = File.ReadLines(RegistryPath)
            .Where(line => line.StartsWith($"| {family} |", StringComparison.Ordinal))
            .ToArray();

        Assert.Single(matchingRows);

        var cells = matchingRows[0].Split('|').Select(cell => cell.Trim()).ToArray();
        Assert.True(cells.Length >= 4, $"Malformed TD-34 registry row for {family}.");

        var mappingText = cells[2];
        var matches = Regex.Matches(
            mappingText,
            @"(?<name>[A-Za-z][A-Za-z0-9]*)\s*=\s*(?<value>\d+)");

        Assert.NotEmpty(matches);

        return matches
            .Cast<Match>()
            .ToDictionary(
                match => match.Groups["name"].Value,
                match => int.Parse(match.Groups["value"].Value, CultureInfo.InvariantCulture),
                StringComparer.Ordinal);
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "SupermarketSystem.sln")))
                return directory.FullName;
        }

        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "SupermarketSystem.sln")))
                return directory.FullName;
        }

        throw new DirectoryNotFoundException(
            "Could not locate SupermarketSystem.sln to load the TD-34 numeric code registry.");
    }
}
