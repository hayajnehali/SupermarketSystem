using System.Text.RegularExpressions;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات مطابقة سجلّي مصدر قيود sync الدائمة (F-51-01/F-51-02/F-51-03): TD-36 الفهرس و TD-37 CSV Manifest
/// يجب أن يسردا نفس أسماء قيود TD-12 الاثنين والثلاثين بالضبط وأن يحفظا النص الدقيق لكل predicate معتمد في
/// TD-12 §9.2/§10.1، مع تغطية كاملة لعقد DDL المُختبَر. هذه اختبارات وثائق تصاحب اختبارات SQL Server 2025؛
/// لا تُنشئ مخططًا ولا تمثل دليل تشغيلي.
/// </summary>
public sealed class DurableMessagingCheckRegistryParityTests
{
    private static readonly Regex MessagingCheckNamePattern =
        new(@"(?<![A-Za-z0-9_])CK_(?:OutboxMessages|InboxMessages|ProcessedOperations|BranchCommands|SyncCheckpoints)\w+", RegexOptions.Compiled);

    private static readonly Regex Td37CheckNamePattern =
        new("^\"[^\"]*\",\"[^\"]*\",\"\\d+\",\"(CK_\\w+)\"", RegexOptions.Compiled);

    private static readonly Regex ContractCheckNamePattern =
        new(@"CONSTRAINT\s+(CK_\w+)\s+CHECK", RegexOptions.Compiled);

    /// <summary>
    /// المجموعة الكاملة المتوقع لأسماء قيود sync في السجلين (35 اسمًا):
    /// 12 قيد حمولة من TD-12 §9.2 + 11 قيد صف محلي مشترك + 2 قيد ProcessedOperations + 9 قيود BranchCommands
    /// المركزية + 2 قيد SyncCheckpoints.
    /// </summary>
    private static readonly string[] ExpectedMessagingCheckNames =
    {
        "CK_OutboxMessages_Payload_IsJson",
        "CK_OutboxMessages_Payload_Size",
        "CK_OutboxMessages_SchemaVersion_Positive",
        "CK_OutboxMessages_AttemptCount_NonNegative",
        "CK_OutboxMessages_DeliveryStatus_Code",
        "CK_OutboxMessages_AggregateSequence_Positive",
        "CK_OutboxMessages_SourceSystem_Code",
        "CK_OutboxMessages_Leased_RequiresLeaseFields",
        "CK_OutboxMessages_Acknowledged_RequiresAcknowledgedAt",
        "CK_OutboxMessages_TerminalState_ClearsLease",
        "CK_InboxMessages_Payload_IsJson",
        "CK_InboxMessages_Payload_Size",
        "CK_InboxMessages_OutcomePayload_IsJson",
        "CK_InboxMessages_OutcomePayload_Size",
        "CK_InboxMessages_SchemaVersion_Positive",
        "CK_InboxMessages_AttemptCount_NonNegative",
        "CK_InboxMessages_ProcessingStatus_Code",
        "CK_InboxMessages_SourceSystem_Code",
        "CK_InboxMessages_Processing_RequiresLeaseFields",
        "CK_InboxMessages_AppliedRejected_RequireProcessedOutcome",
        "CK_InboxMessages_Quarantined_RequiresProcessedError",
        "CK_InboxMessages_NonProcessing_ClearsLease",
        "CK_ProcessedOperations_ResultPayload_IsJson",
        "CK_ProcessedOperations_ResultPayload_Size",
        "CK_BranchCommands_Payload_IsJson",
        "CK_BranchCommands_Payload_Size",
        "CK_BranchCommands_OutcomePayload_IsJson",
        "CK_BranchCommands_OutcomePayload_Size",
        "CK_BranchCommands_SchemaVersion_Positive",
        "CK_BranchCommands_CommandStatus_Code",
        "CK_BranchCommands_Leased_RequiresLeaseFields",
        "CK_BranchCommands_Acknowledged_RequiresResult",
        "CK_BranchCommands_TerminalState_ClearsLease",
        "CK_SyncCheckpoints_Direction_Code",
        "CK_SyncCheckpoints_LastAcknowledgedSequence_NonNegative",
    };

    /// <summary>
    /// كل predicate معماري معتمد كما هو مكتوب حرفيًا في TD-12 §9.2 (L285–296) و§10.1 (L316–338)؛
    /// القيود المسردة هنا هي المعتمدة وحدها ولا تُعاد صياغتها.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string[]> ExpectedMessagingCheckPredicates =
        new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["CK_OutboxMessages_Payload_IsJson"] = new[] { "ISJSON(Payload, OBJECT) = 1" },
            ["CK_OutboxMessages_Payload_Size"] = new[] { "DATALENGTH(Payload) <= 262144" },
            ["CK_OutboxMessages_SchemaVersion_Positive"] = new[] { "SchemaVersion > 0" },
            ["CK_OutboxMessages_AttemptCount_NonNegative"] = new[] { "AttemptCount >= 0" },
            ["CK_OutboxMessages_DeliveryStatus_Code"] = new[] { "DeliveryStatus IN (0,1,2,3)" },
            ["CK_OutboxMessages_AggregateSequence_Positive"] = new[] { "AggregateSequence IS NULL OR AggregateSequence > 0" },
            ["CK_OutboxMessages_SourceSystem_Code"] = new[] { "SourceSystem IN (1,2)" },
            ["CK_OutboxMessages_Leased_RequiresLeaseFields"] = new[] { "DeliveryStatus <> 1 OR (LeaseOwner IS NOT NULL AND LeaseUntilUtc IS NOT NULL)" },
            ["CK_OutboxMessages_Acknowledged_RequiresAcknowledgedAt"] = new[] { "DeliveryStatus <> 2 OR AcknowledgedAtUtc IS NOT NULL" },
            ["CK_OutboxMessages_TerminalState_ClearsLease"] = new[] { "DeliveryStatus NOT IN (2,3) OR (LeaseOwner IS NULL AND LeaseUntilUtc IS NULL)" },
            ["CK_InboxMessages_Payload_IsJson"] = new[] { "ISJSON(Payload, OBJECT) = 1" },
            ["CK_InboxMessages_Payload_Size"] = new[] { "DATALENGTH(Payload) <= 262144" },
            ["CK_InboxMessages_OutcomePayload_IsJson"] = new[] { "OutcomePayload IS NULL OR ISJSON(OutcomePayload, OBJECT) = 1" },
            ["CK_InboxMessages_OutcomePayload_Size"] = new[] { "OutcomePayload IS NULL OR DATALENGTH(OutcomePayload) <= 65536" },
            ["CK_InboxMessages_SchemaVersion_Positive"] = new[] { "SchemaVersion > 0" },
            ["CK_InboxMessages_AttemptCount_NonNegative"] = new[] { "AttemptCount >= 0" },
            ["CK_InboxMessages_ProcessingStatus_Code"] = new[] { "ProcessingStatus IN (0,1,2,3,4)" },
            ["CK_InboxMessages_SourceSystem_Code"] = new[] { "SourceSystem IN (1,2)" },
            ["CK_InboxMessages_Processing_RequiresLeaseFields"] = new[] { "ProcessingStatus <> 1 OR (LeaseOwner IS NOT NULL AND LeaseUntilUtc IS NOT NULL)" },
            ["CK_InboxMessages_AppliedRejected_RequireProcessedOutcome"] = new[] { "ProcessingStatus NOT IN (2,3) OR (ProcessedAtUtc IS NOT NULL AND OutcomeCode IS NOT NULL)" },
            ["CK_InboxMessages_Quarantined_RequiresProcessedError"] = new[] { "ProcessingStatus <> 4 OR (ProcessedAtUtc IS NOT NULL AND LastErrorCode IS NOT NULL)" },
            ["CK_InboxMessages_NonProcessing_ClearsLease"] = new[] { "ProcessingStatus IN (0,1) OR (LeaseOwner IS NULL AND LeaseUntilUtc IS NULL)" },
            ["CK_ProcessedOperations_ResultPayload_IsJson"] = new[] { "ResultPayload IS NULL OR ISJSON(ResultPayload, OBJECT) = 1" },
            ["CK_ProcessedOperations_ResultPayload_Size"] = new[] { "ResultPayload IS NULL OR DATALENGTH(ResultPayload) <= 65536" },
            ["CK_BranchCommands_Payload_IsJson"] = new[] { "ISJSON(Payload, OBJECT) = 1" },
            ["CK_BranchCommands_Payload_Size"] = new[] { "DATALENGTH(Payload) <= 262144" },
            ["CK_BranchCommands_OutcomePayload_IsJson"] = new[] { "OutcomePayload IS NULL OR ISJSON(OutcomePayload, OBJECT) = 1" },
            ["CK_BranchCommands_OutcomePayload_Size"] = new[] { "OutcomePayload IS NULL OR DATALENGTH(OutcomePayload) <= 65536" },
            ["CK_BranchCommands_SchemaVersion_Positive"] = new[] { "SchemaVersion > 0" },
            ["CK_BranchCommands_CommandStatus_Code"] = new[] { "CommandStatus IN (0,1,2,4)" },
            ["CK_BranchCommands_Leased_RequiresLeaseFields"] = new[] { "CommandStatus <> 1 OR (LeaseOwner IS NOT NULL AND LeaseUntilUtc IS NOT NULL)" },
            ["CK_BranchCommands_Acknowledged_RequiresResult"] = new[] { "CommandStatus <> 2 OR (AcknowledgedAtUtc IS NOT NULL AND OutcomeCode IS NOT NULL)" },
            ["CK_BranchCommands_TerminalState_ClearsLease"] = new[] { "CommandStatus NOT IN (2,4) OR (LeaseOwner IS NULL AND LeaseUntilUtc IS NULL)" },
            ["CK_SyncCheckpoints_Direction_Code"] = new[] { "Direction IN (1,2)" },
            ["CK_SyncCheckpoints_LastAcknowledgedSequence_NonNegative"] = new[] { "LastAcknowledgedSequence IS NULL OR LastAcknowledgedSequence >= 0" },
        };

    /// <summary>
    /// TD-36 و TD-37 يسردان نفس أسماء قيود sync الخمسة والثلاثين بالضبط؛
    /// وكل اسم في عقد DDL المُختبَر موجود في السجلين.
    /// </summary>
    [Fact]
    public void Td36_And_Td37_Index_The_Same_Messaging_Check_Names()
    {
        var (td36Lines, td37Rows) = LoadRegistries();

        var td36Names = td36Lines
            .SelectMany(line => MessagingCheckNamePattern.Matches(line).Select(match => match.Value))
            .ToHashSet(StringComparer.Ordinal);
        var td37Names = td37Rows
            .Select(row => row.Name)
            .ToHashSet(StringComparer.Ordinal);

        var expected = ExpectedMessagingCheckNames.ToHashSet(StringComparer.Ordinal);
        Assert.True(
            td36Names.SetEquals(expected),
            DescribeSetDifference("TD-36", td36Names, expected));
        Assert.True(
            td37Names.SetEquals(expected),
            DescribeSetDifference("TD-37", td37Names, expected));

        // عقد DDL المعزول المستخدم في اختبارات السلوك يجب أن يكون مغطى بالكامل في السجلين.
        var contractNames = ExtractContractCheckNames(DurableMessagingContractSchemas.Central)
            .Concat(ExtractContractCheckNames(DurableMessagingContractSchemas.Branch))
            .ToHashSet(StringComparer.Ordinal);
        var uncovered = contractNames.Except(td36Names, StringComparer.Ordinal).OrderBy(name => name, StringComparer.Ordinal);
        Assert.True(
            contractNames.IsSubsetOf(td36Names),
            $"Contract checks missing from TD-36/TD-37 registries: [{string.Join(", ", uncovered)}].");
    }

    /// <summary>
    /// كل predicate في القاموس المعتمد محفوظ حرفيًا في TD-36 **معًا مع** شهادة صفّ TD-37 للمصدر،
    /// وموجود فعليًا داخل عقد DDL المُختبَر بصيغة CHECK (predicate)؛ أي إعادة صياغة أو فقدان النص
    /// في أي من السجلين أو العقد يُفشل الاختبار.
    /// </summary>
    [Fact]
    public void Both_Registries_And_Contract_Ddl_Preserve_The_Exact_Approved_Predicate_For_Every_Messaging_Check()
    {
        Assert.Equal(
            ExpectedMessagingCheckNames.ToHashSet(StringComparer.Ordinal),
            ExpectedMessagingCheckPredicates.Keys.ToHashSet(StringComparer.Ordinal));

        var (td36Lines, td37Rows) = LoadRegistries();
        var contractDdl = DurableMessagingContractSchemas.Central + DurableMessagingContractSchemas.Branch;

        foreach (var entry in ExpectedMessagingCheckPredicates)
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

                var preservedInContractDdl = contractDdl.Contains($"CHECK ({predicate})", StringComparison.Ordinal);

                Assert.True(
                    preservedInTd36 && preservedInTd37 && preservedInContractDdl,
                    $"Both registries and the contract DDL must preserve the exact predicate for {entry.Key}. " +
                    $"TD-36 preserved: {preservedInTd36}; TD-37 preserved: {preservedInTd37}; " +
                    $"contract DDL preserved: {preservedInContractDdl}. Predicate: {predicate}");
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
            if (!name.StartsWith("CK_OutboxMessages", StringComparison.Ordinal) &&
                !name.StartsWith("CK_InboxMessages", StringComparison.Ordinal) &&
                !name.StartsWith("CK_ProcessedOperations", StringComparison.Ordinal) &&
                !name.StartsWith("CK_BranchCommands", StringComparison.Ordinal) &&
                !name.StartsWith("CK_SyncCheckpoints", StringComparison.Ordinal))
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
        return $"{registry} messaging CHECK registry differs from the TD-12 design registry. " +
               $"Missing: [{string.Join(", ", missing)}]. Extra: [{string.Join(", ", extra)}].";
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "SupermarketSystem.sln")))
                return directory.FullName;

        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "SupermarketSystem.sln")))
                return directory.FullName;

        throw new DirectoryNotFoundException("Could not locate SupermarketSystem.sln for the durable messaging check registry parity tests.");
    }
}
