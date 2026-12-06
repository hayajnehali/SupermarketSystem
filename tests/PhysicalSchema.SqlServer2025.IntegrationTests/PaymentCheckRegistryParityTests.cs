using System.Text.RegularExpressions;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات مطابقة سجلّي مصدر قيود CHECK المدفوعات (F-47-06): TD-36 الفهرس و TD-37 CSV Manifest
/// يجب أن يسردا نفس أسماء قيود payments بالضبط وأن يحفظا النص الدقيق لكل predicate معتمد في TD-32H/TD-32G.
/// هذه اختبارات وثائق تصاحب اختبارات SQL Server 2025؛ لا تُنشئ مخططًا ولا تمثل دليل تشغيلي.
/// </summary>
public sealed class PaymentCheckRegistryParityTests
{
    private static readonly Regex PaymentsCheckNamePattern =
        new(@"(?<![A-Za-z0-9_])CK_(?:Payment|Refund)\w+", RegexOptions.Compiled);

    private static readonly Regex Td37CheckNamePattern =
        new("^\"[^\"]*\",\"[^\"]*\",\"\\d+\",\"(CK_\\w+)\"", RegexOptions.Compiled);

    private static readonly Regex ContractCheckNamePattern =
        new(@"CONSTRAINT\s+(CK_\w+)\s+CHECK", RegexOptions.Compiled);

    /// <summary>
    /// المجموعة الكاملة المتوقع لأسماء قيود payments في السجلين (37 اسمًا):
    /// 28 اسمًا من عقد DDL المُختبَر + 6 قيود payload من TD-32H §19.1 + قيدي RefundLines من §15.1
    /// + قيد AllocatedRefundAmount الإيجابي لـ RefundTenderAllocations من TD-21/TD-32H §17.3.
    /// </summary>
    private static readonly string[] ExpectedPaymentsCheckNames =
    {
        "CK_PaymentAttempts_AttemptNumber_Positive",
        "CK_PaymentAttempts_AttemptStatus_Code",
        "CK_PaymentProviderAccounts_Environment_Code",
        "CK_PaymentProviderConfigurations_EffectivePeriod_Valid",
        "CK_PaymentProviderConfigurations_Environment_Code",
        "CK_PaymentProviderConfigurations_PublicConfiguration_Representation",
        "CK_PaymentProviderEvents_AdapterSchemaVersion_Valid",
        "CK_PaymentProviderEvents_PayloadFormat_Code",
        "CK_PaymentProviderEvents_ProcessingStatus_Code",
        "CK_PaymentProviderEvents_SanitizedPayload_Representation",
        "CK_PaymentProviders_ProviderStatus_Code",
        "CK_PaymentProviders_SupportedCurrencies_Representation",
        "CK_PaymentReconciliationLines_Amounts_NonNegative",
        "CK_PaymentReconciliationLines_DifferenceAmount_Consistent",
        "CK_PaymentReconciliationLines_MatchStatus_Code",
        "CK_PaymentReconciliationLines_ResolutionStatus_Code",
        "CK_PaymentReconciliations_ImportMetadata_Representation",
        "CK_PaymentReconciliations_ReconciliationStatus_Code",
        "CK_PaymentTransactions_Amount_Positive",
        "CK_PaymentTransactions_ConfirmationSource_Code",
        "CK_PaymentTransactions_SourceType_Code",
        "CK_PaymentTransactions_TransactionStatus_Code",
        "CK_PaymentMethods_IntegrationMode_Code",
        "CK_PaymentMethods_MethodType_Code",
        "CK_RefundExecutions_CentralCommandId_Representation",
        "CK_RefundExecutions_RefundAmount_Positive",
        "CK_RefundExecutions_SourceType_Code",
        "CK_RefundLines_LineRefundAmount_Positive",
        "CK_RefundLines_RefundedQuantity_Positive_WhenPresent",
        "CK_RefundMethodExceptionDecisions_ApprovedRefundMethod_Representation",
        "CK_RefundMethodExceptionDecisions_Decision_Code",
        "CK_RefundMethodExceptionRequests_RequestStatus_Code",
        "CK_Refunds_RefundAmount_Positive",
        "CK_Refunds_RefundStatus_Code",
        "CK_Refunds_SourceType_Code",
        "CK_Refunds_RequestedByActor_Representation",
        "CK_RefundTenderAllocations_AllocatedRefundAmount_Positive",
    };

    /// <summary>
    /// كل predicate معماري معتمد كما هو مكتوب حرفيًا في TD-32H §§13/15.1/17.5/18/19.1 و TD-32G §20؛
    /// القيم المزدوجة (Central/Branch) تمثل ملكية كل قاعدة على حدة.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string[]> ExpectedPaymentsCheckPredicates =
        new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["CK_PaymentProviders_ProviderStatus_Code"] = new[] { "ProviderStatus IN (1,2,3)" },
            ["CK_PaymentMethods_MethodType_Code"] = new[] { "MethodType IN (1,2)" },
            ["CK_PaymentMethods_IntegrationMode_Code"] = new[] { "IntegrationMode IN (1,2)" },
            ["CK_PaymentProviderConfigurations_Environment_Code"] = new[] { "Environment IN (1,2)" },
            ["CK_PaymentProviderAccounts_Environment_Code"] = new[] { "Environment IN (1,2)" },
            ["CK_PaymentTransactions_SourceType_Code"] = new[] { "SourceType IN (1,2)", "SourceType IN (1)" },
            ["CK_PaymentTransactions_ConfirmationSource_Code"] = new[] { "ConfirmationSource IN (1,2)", "ConfirmationSource IN (1)" },
            ["CK_PaymentTransactions_TransactionStatus_Code"] = new[] { "TransactionStatus IN (1,2,3,4,5)" },
            ["CK_PaymentAttempts_AttemptStatus_Code"] = new[] { "AttemptStatus IN (1,2,3,4,5)" },
            ["CK_PaymentProviderEvents_ProcessingStatus_Code"] = new[] { "ProcessingStatus IN (1,2,3,4,5)" },
            ["CK_Refunds_SourceType_Code"] = new[] { "SourceType IN (1,3,4)", "SourceType IN (1,3)" },
            ["CK_Refunds_RefundStatus_Code"] = new[] { "RefundStatus IN (1,2,3,4,5,6,7)" },
            ["CK_RefundMethodExceptionRequests_RequestStatus_Code"] = new[] { "RequestStatus IN (1,2,3)" },
            ["CK_RefundMethodExceptionDecisions_Decision_Code"] = new[] { "Decision IN (1,2)" },
            ["CK_PaymentReconciliations_ReconciliationStatus_Code"] = new[] { "ReconciliationStatus IN (1,2,3,4,5,6)" },
            ["CK_PaymentReconciliationLines_MatchStatus_Code"] = new[] { "MatchStatus IN (1,2,3,4,5)" },
            ["CK_PaymentReconciliationLines_ResolutionStatus_Code"] = new[] { "ResolutionStatus IN (1,2,3)" },
            ["CK_RefundExecutions_SourceType_Code"] = new[] { "SourceType IN (1,2)" },
            ["CK_PaymentTransactions_Amount_Positive"] = new[] { "Amount > 0" },
            ["CK_PaymentAttempts_AttemptNumber_Positive"] = new[] { "AttemptNumber > 0" },
            ["CK_Refunds_RefundAmount_Positive"] = new[] { "RefundAmount > 0" },
            ["CK_RefundTenderAllocations_AllocatedRefundAmount_Positive"] = new[] { "AllocatedRefundAmount > 0" },
            ["CK_RefundExecutions_RefundAmount_Positive"] = new[] { "RefundAmount > 0" },
            ["CK_RefundExecutions_CentralCommandId_Representation"] = new[]
            {
                "((SourceType = 2 AND CentralCommandId IS NOT NULL) OR SourceType = 1)",
            },
            ["CK_PaymentProviderConfigurations_EffectivePeriod_Valid"] = new[]
            {
                "EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc",
            },
            ["CK_PaymentReconciliationLines_Amounts_NonNegative"] = new[]
            {
                "ProviderAmount >= 0 AND (SystemAmount IS NULL OR SystemAmount >= 0)",
            },
            ["CK_PaymentReconciliationLines_DifferenceAmount_Consistent"] = new[]
            {
                "DifferenceAmount = ProviderAmount - COALESCE(SystemAmount, 0)",
            },
            ["CK_RefundMethodExceptionDecisions_ApprovedRefundMethod_Representation"] = new[]
            {
                "((Decision = 1 AND ApprovedRefundMethodId IS NOT NULL) OR (Decision = 2 AND ApprovedRefundMethodId IS NULL))",
            },
            ["CK_Refunds_RequestedByActor_Representation"] = new[]
            {
                "((SourceType IN (1,3) AND RequestedByEmployeeId IS NOT NULL AND RequestedByUserId IS NULL) OR (SourceType = 4 AND RequestedByEmployeeId IS NULL AND RequestedByUserId IS NOT NULL))",
            },
            ["CK_RefundLines_RefundedQuantity_Positive_WhenPresent"] = new[]
            {
                "RefundedQuantity IS NULL OR RefundedQuantity > 0",
            },
            ["CK_RefundLines_LineRefundAmount_Positive"] = new[] { "LineRefundAmount > 0" },
            ["CK_PaymentProviders_SupportedCurrencies_Representation"] = new[]
            {
                "(SupportedCurrencies IS NULL AND SupportedCurrenciesSchemaVersion IS NULL) OR (SupportedCurrencies IS NOT NULL AND SupportedCurrenciesSchemaVersion = 1 AND ISJSON(SupportedCurrencies, ARRAY) = 1 AND DATALENGTH(SupportedCurrencies) <= 4096)",
            },
            ["CK_PaymentProviderConfigurations_PublicConfiguration_Representation"] = new[]
            {
                "(PublicConfiguration IS NULL AND PublicConfigurationSchemaVersion IS NULL) OR (PublicConfiguration IS NOT NULL AND PublicConfigurationSchemaVersion = 1 AND ISJSON(PublicConfiguration, OBJECT) = 1 AND DATALENGTH(PublicConfiguration) <= 16384)",
            },
            ["CK_PaymentProviderEvents_PayloadFormat_Code"] = new[] { "PayloadFormat IN ('JSON','XML','TEXT')" },
            ["CK_PaymentProviderEvents_SanitizedPayload_Representation"] = new[]
            {
                "(SanitizedPayload IS NULL OR DATALENGTH(SanitizedPayload) <= 65536) AND (PayloadFormat <> 'JSON' OR SanitizedPayload IS NULL OR ISJSON(SanitizedPayload, OBJECT) = 1)",
            },
            ["CK_PaymentProviderEvents_AdapterSchemaVersion_Valid"] = new[]
            {
                "LEN(LTRIM(RTRIM(AdapterSchemaVersion))) > 0 AND (ProviderSchemaVersion IS NULL OR LEN(LTRIM(RTRIM(ProviderSchemaVersion))) > 0)",
            },
            ["CK_PaymentReconciliations_ImportMetadata_Representation"] = new[]
            {
                "(SanitizedImportMetadata IS NULL AND ImportMetadataSchemaVersion IS NULL) OR (SanitizedImportMetadata IS NOT NULL AND ImportMetadataSchemaVersion = 1 AND ISJSON(SanitizedImportMetadata, OBJECT) = 1 AND DATALENGTH(SanitizedImportMetadata) <= 16384)",
            },
        };

    /// <summary>
    /// TD-36 و TD-37 يسردان نفس أسماء قيود payments بالضبط (37 اسمًا)،
    /// وكل اسم في عقد DDL المُختبَر موجود في السجلين.
    /// </summary>
    [Fact]
    public void Td36_And_Td37_Index_The_Same_Payments_Check_Names()
    {
        var (td36Lines, td37Rows) = LoadRegistries();

        var td36Names = td36Lines
            .SelectMany(line => PaymentsCheckNamePattern.Matches(line).Select(match => match.Value))
            .ToHashSet(StringComparer.Ordinal);
        var td37Names = td37Rows
            .Select(row => row.Name)
            .ToHashSet(StringComparer.Ordinal);

        var expected = ExpectedPaymentsCheckNames.ToHashSet(StringComparer.Ordinal);
        Assert.True(
            td36Names.SetEquals(expected),
            DescribeSetDifference("TD-36", td36Names, expected));
        Assert.True(
            td37Names.SetEquals(expected),
            DescribeSetDifference("TD-37", td37Names, expected));

        // عقد DDL المعزول المستخدم في اختبارات السلوك يجب أن يكون مغطى بالكامل في السجلين.
        var contractNames = ExtractContractCheckNames(PaymentContractSchemas.Central)
            .Concat(ExtractContractCheckNames(PaymentContractSchemas.Branch))
            .ToHashSet(StringComparer.Ordinal);
        var uncovered = contractNames.Except(td36Names, StringComparer.Ordinal).OrderBy(name => name, StringComparer.Ordinal);
        Assert.True(
            contractNames.IsSubsetOf(td36Names),
            $"Contract checks missing from TD-36/TD-37 registries: [{string.Join(", ", uncovered)}].");
    }

    /// <summary>
    /// كل predicate في القاموس المعتمد محفوظ حرفيًا في TD-36 **معًا مع** شهادة صفّ TD-37 للمصدر؛
    /// أي إعادة صياغة أو فقدان النص في أي من السجلين يُفشل الاختبار (لا يكفي وجوده في أحدهما).
    /// </summary>
    [Fact]
    public void Both_Registries_Preserve_The_Exact_Approved_Predicate_For_Every_Payments_Check()
    {
        Assert.Equal(
            ExpectedPaymentsCheckNames.ToHashSet(StringComparer.Ordinal),
            ExpectedPaymentsCheckPredicates.Keys.ToHashSet(StringComparer.Ordinal));

        var (td36Lines, td37Rows) = LoadRegistries();

        foreach (var entry in ExpectedPaymentsCheckPredicates)
        {
            foreach (var predicate in entry.Value)
            {
                var preservedInTd36 = td36Lines.Any(line =>
                    line.Contains(entry.Key, StringComparison.Ordinal) &&
                    line.Contains(predicate, StringComparison.Ordinal));

                // تُفحص شهادة المصدر في السطر الكامل للصف لأن أعمدة CSV تُقدَّم كما وردت في المصدر.
                var preservedInTd37 = td37Rows.Any(row =>
                    string.Equals(row.Name, entry.Key, StringComparison.Ordinal) &&
                    row.Line.Contains(predicate, StringComparison.Ordinal));

                Assert.True(
                    preservedInTd36 && preservedInTd37,
                    $"Both registries must preserve the exact predicate for {entry.Key}. " +
                    $"TD-36 preserved: {preservedInTd36}; TD-37 preserved: {preservedInTd37}. Predicate: {predicate}");
            }
        }
    }

    private static (string[] Td36Lines, IReadOnlyList<(string Name, string Line)> Td37Rows) LoadRegistries()
    {
        var root = FindRepositoryRoot();
        var td36Path = Path.Combine(root, "docs", "technical-design", "36-physical-check-constraint-source-index.md");
        var td37Path = Path.Combine(root, "docs", "technical-design", "37-physical-check-source-manifest.csv");

        var td36Lines = File.ReadAllLines(td36Path);

        var td37Rows = new List<(string Name, string Line)>();
        foreach (var line in File.ReadAllLines(td37Path))
        {
            var nameMatch = Td37CheckNamePattern.Match(line);
            if (!nameMatch.Success)
            {
                continue;
            }

            var name = nameMatch.Groups[1].Value;
            if (!name.StartsWith("CK_Payment", StringComparison.Ordinal) &&
                !name.StartsWith("CK_Refund", StringComparison.Ordinal))
            {
                continue;
            }

            td37Rows.Add((name, line));
        }

        return (td36Lines, td37Rows);
    }

    private static IReadOnlyCollection<string> ExtractContractCheckNames(string contractDdl) =>
        ContractCheckNamePattern.Matches(contractDdl).Select(match => match.Groups[1].Value).ToArray();

    private static string DescribeSetDifference(string registry, HashSet<string> actual, HashSet<string> expected)
    {
        var missing = expected.Except(actual, StringComparer.Ordinal).OrderBy(name => name, StringComparer.Ordinal);
        var extra = actual.Except(expected, StringComparer.Ordinal).OrderBy(name => name, StringComparer.Ordinal);
        return $"{registry} payments check names differ. Missing: [{string.Join(", ", missing)}]. Extra: [{string.Join(", ", extra)}].";
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "SupermarketSystem.sln")))
                return directory.FullName;

        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "SupermarketSystem.sln")))
                return directory.FullName;

        throw new DirectoryNotFoundException("Could not locate SupermarketSystem.sln for the payment check registry parity tests.");
    }
}
