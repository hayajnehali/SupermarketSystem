using System.Text.RegularExpressions;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات مطابقة سجلّي مصدر قيود Online/Fulfillment وCRM/Loyalty (F-48-04/F-48-05 وF-49-05):
/// TD-36 الفهرس و TD-37 CSV Manifest يجب أن يسردا نفس الأسماء السبعة والعشرين بالضبط وأن يحفظا النص
/// الدقيق لكل predicate معتمد، مع تغطية كاملة لعقد DDL المُختبَر. هذه اختبارات وثائق تصاحب اختبارات
/// SQL Server 2025؛ لا تُنشئ مخططًا ولا تمثل دليل تشغيلي.
/// </summary>
public sealed class FulfillmentCrmCheckRegistryParityTests
{
    private static readonly Regex Td37CheckNamePattern =
        new("^\"[^\"]*\",\"[^\"]*\",\"\\d+\",\"(CK_\\w+)\"", RegexOptions.Compiled);

    private static readonly Regex ContractCheckNamePattern =
        new(@"CONSTRAINT\s+(CK_\w+)\s+CHECK", RegexOptions.Compiled);

    /// <summary>
    /// التسجيل الكامل المتوقع: 24 قيدًا Central (سبعة في TD-36 §15، خمسة عشر في §13، وقيدا IsJson
    /// وSourceType المسردان في §5) وثلاثة قيود Branch في §15.
    /// </summary>
    private static readonly string[] ExpectedCheckNames =
    {
        "CK_CartLines_Quantity_Positive",
        "CK_DeliveryFeeRules_FeeAmount_NonNegative",
        "CK_DeliveryFeeRules_EffectivePeriod_Valid",
        "CK_FreeDeliveryRules_EffectivePeriod_Valid",
        "CK_StorePolicies_MinimumOrderAmount_NonNegative",
        "CK_NotificationDeliveryAttempts_AttemptNumber_Positive",
        "CK_PickupRetentionPolicies_RetentionDurationValue_Positive",
        "CK_FreeDeliveryRules_ConditionPayload_Size",
        "CK_FreeDeliveryRules_ConditionPayload_IsJson",
        "CK_LoyaltyProgramRules_EarningRulePayload_IsJson",
        "CK_LoyaltyProgramRules_EarningRulePayload_Size",
        "CK_LoyaltyProgramRules_RedemptionRulePayload_IsJson",
        "CK_LoyaltyProgramRules_RedemptionRulePayload_Size",
        "CK_CustomerPhoneVerifications_AttemptCount_NonNegative",
        "CK_CustomerPhoneVerifications_ExpiryPeriod_Valid",
        "CK_LoyaltyProgramRules_PointsValidityDays_Positive",
        "CK_LoyaltyProgramRules_EffectivePeriod_Valid",
        "CK_LoyaltyPointLots_EarnedPoints_Positive",
        "CK_LoyaltyPointLots_RemainingPoints_Bounded",
        "CK_LoyaltyPointLots_ExpiryPeriod_Valid",
        "CK_LoyaltyPointLotAllocations_AllocatedPoints_Positive",
        "CK_ComplaintAssignments_UnassignedAfterAssigned",
        "CK_CustomerDuplicateResolutions_DifferentCustomers",
        "CK_LoyaltyPointTransactions_SourceType_Code",
        "CK_PickingLines_PickedQuantity_Bounded",
        "CK_PickingLineScans_ScannedBarcode_NotEmpty",
        "CK_FailedDeliveryReturnLines_ReturnedQuantity_Positive",
    };

    /// <summary>
    /// كل predicate معماري معتمد كما هو مكتوب حرفيًا في TD-36 §13/§15 و§5؛ القيود المسردة هنا هي
    /// المعتمدة وحدها ولا تُعاد صياغتها.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string> ExpectedCheckPredicates =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["CK_CartLines_Quantity_Positive"] = "Quantity > 0",
            ["CK_DeliveryFeeRules_FeeAmount_NonNegative"] = "FeeAmount >= 0",
            ["CK_DeliveryFeeRules_EffectivePeriod_Valid"] =
                "EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc",
            ["CK_FreeDeliveryRules_EffectivePeriod_Valid"] = "EffectiveToUtc > EffectiveFromUtc",
            ["CK_StorePolicies_MinimumOrderAmount_NonNegative"] = "MinimumOrderAmount >= 0",
            ["CK_NotificationDeliveryAttempts_AttemptNumber_Positive"] = "AttemptNumber > 0",
            ["CK_PickupRetentionPolicies_RetentionDurationValue_Positive"] = "RetentionDurationValue > 0",
            ["CK_FreeDeliveryRules_ConditionPayload_Size"] = "DATALENGTH(ConditionPayload) <= 8192",
            ["CK_FreeDeliveryRules_ConditionPayload_IsJson"] = "ISJSON(ConditionPayload, OBJECT) = 1",
            ["CK_LoyaltyProgramRules_EarningRulePayload_IsJson"] = "ISJSON(EarningRulePayload, OBJECT) = 1",
            ["CK_LoyaltyProgramRules_EarningRulePayload_Size"] = "DATALENGTH(EarningRulePayload) <= 16384",
            ["CK_LoyaltyProgramRules_RedemptionRulePayload_IsJson"] = "ISJSON(RedemptionRulePayload, OBJECT) = 1",
            ["CK_LoyaltyProgramRules_RedemptionRulePayload_Size"] = "DATALENGTH(RedemptionRulePayload) <= 16384",
            ["CK_CustomerPhoneVerifications_AttemptCount_NonNegative"] = "AttemptCount >= 0",
            ["CK_CustomerPhoneVerifications_ExpiryPeriod_Valid"] = "ExpiresAtUtc > IssuedAtUtc",
            ["CK_LoyaltyProgramRules_PointsValidityDays_Positive"] = "PointsValidityDays > 0",
            ["CK_LoyaltyProgramRules_EffectivePeriod_Valid"] =
                "EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc",
            ["CK_LoyaltyPointLots_EarnedPoints_Positive"] = "EarnedPoints > 0",
            ["CK_LoyaltyPointLots_RemainingPoints_Bounded"] =
                "RemainingPoints >= 0 AND RemainingPoints <= EarnedPoints",
            ["CK_LoyaltyPointLots_ExpiryPeriod_Valid"] = "ExpiresAtUtc > EarnedAtUtc",
            ["CK_LoyaltyPointLotAllocations_AllocatedPoints_Positive"] = "AllocatedPoints > 0",
            ["CK_ComplaintAssignments_UnassignedAfterAssigned"] =
                "UnassignedAtUtc IS NULL OR UnassignedAtUtc > AssignedAtUtc",
            ["CK_CustomerDuplicateResolutions_DifferentCustomers"] = "DuplicateCustomerId <> CanonicalCustomerId",
            ["CK_LoyaltyPointTransactions_SourceType_Code"] = "SourceType IN (1,2,3,4,5)",
            ["CK_PickingLines_PickedQuantity_Bounded"] =
                "PickedQuantity >= 0 AND PickedQuantity <= OrderedQuantity",
            ["CK_PickingLineScans_ScannedBarcode_NotEmpty"] = "LEN(LTRIM(RTRIM(ScannedBarcode))) > 0",
            ["CK_FailedDeliveryReturnLines_ReturnedQuantity_Positive"] = "ReturnedQuantity > 0",
        };

    /// <summary>
    /// TD-36 و TD-37 يسردان نفس الأسماء السبعة والعشرين بالضبط، وعقد DDL المُختبَر يعرّف بالضبط هذه
    /// الأسماء دون أي قيد إضافي أو ناقص.
    /// </summary>
    [Fact]
    public void Td36_And_Td37_Index_The_Same_27_Fulfillment_Crm_Check_Names()
    {
        var expected = ExpectedCheckNames.ToHashSet(StringComparer.Ordinal);
        Assert.Equal(27, expected.Count);

        var (td36Lines, td37Rows) = LoadRegistries();

        foreach (var name in expected)
        {
            Assert.True(
                td36Lines.Any(line => line.Contains(name, StringComparison.Ordinal)),
                $"TD-36 does not index {name}.");
            Assert.True(
                td37Rows.Any(row => string.Equals(row.Name, name, StringComparison.Ordinal)),
                $"TD-37 does not index {name}.");
        }

        var contractNames = ExtractContractCheckNames(FulfillmentCrmContractSchemas.Central)
            .Concat(ExtractContractCheckNames(FulfillmentCrmContractSchemas.Branch))
            .ToHashSet(StringComparer.Ordinal);
        Assert.True(
            contractNames.SetEquals(expected),
            "Contract DDL CHECK names differ from the 27 design declarations. " +
            $"Missing: [{string.Join(", ", expected.Except(contractNames, StringComparer.Ordinal))}]. " +
            $"Extra: [{string.Join(", ", contractNames.Except(expected, StringComparer.Ordinal))}].");
    }

    /// <summary>
    /// كل predicate في القاموس المعتمد محفوظ حرفيًا في TD-36 **معًا مع** اسم القيد في نفس السطر،
    /// وفي شهادة صفّ TD-37 للمصدر، وموجود فعليًا داخل عقد DDL المُختبَر بصيغة CHECK (predicate)؛
    /// أي إعادة صياغة أو فقدان النص في أي من السجلين أو العقد يُفشل الاختبار.
    /// </summary>
    [Fact]
    public void Both_Registries_And_Contract_Ddl_Preserve_The_Exact_Approved_Predicate_For_Every_Check()
    {
        Assert.True(
            ExpectedCheckNames.ToHashSet(StringComparer.Ordinal)
                .SetEquals(ExpectedCheckPredicates.Keys),
            "The approved predicate dictionary must cover exactly the 27 design check names.");

        var (td36Lines, td37Rows) = LoadRegistries();
        var contractDdl = FulfillmentCrmContractSchemas.Central + FulfillmentCrmContractSchemas.Branch;

        foreach (var entry in ExpectedCheckPredicates)
        {
            var preservedInTd36 = td36Lines.Any(line =>
                line.Contains(entry.Key, StringComparison.Ordinal) &&
                line.Contains(entry.Value, StringComparison.Ordinal));

            // تُفحص شهادة المصدر في السطر الكامل للصف لأن أعمدة CSV تُقدَّم كما وردت في المصدر.
            var preservedInTd37 = td37Rows.Any(row =>
                string.Equals(row.Name, entry.Key, StringComparison.Ordinal) &&
                row.Line.Contains(entry.Value, StringComparison.Ordinal));

            var preservedInContractDdl = contractDdl.Contains($"CHECK ({entry.Value})", StringComparison.Ordinal);

            Assert.True(
                preservedInTd36 && preservedInTd37 && preservedInContractDdl,
                $"Both registries and the contract DDL must preserve the exact predicate for {entry.Key}. " +
                $"TD-36 preserved: {preservedInTd36}; TD-37 preserved: {preservedInTd37}; " +
                $"contract DDL preserved: {preservedInContractDdl}. Predicate: {entry.Value}");
        }
    }

    private static (string[] Td36Lines, IReadOnlyList<(string Name, string Line)> Td37Rows) LoadRegistries()
    {
        var root = FindRepositoryRoot();
        var td36Path = Path.Combine(root, "docs", "technical-design", "36-physical-check-constraint-source-index.md");
        var td37Path = Path.Combine(root, "docs", "technical-design", "37-physical-check-source-manifest.csv");

        var expected = ExpectedCheckNames.ToHashSet(StringComparer.Ordinal);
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
            if (!expected.Contains(name))
            {
                continue;
            }

            td37Rows.Add((name, line));
        }

        return (td36Lines, td37Rows);
    }

    private static IReadOnlyCollection<string> ExtractContractCheckNames(string contractDdl) =>
        ContractCheckNamePattern.Matches(contractDdl).Select(match => match.Groups[1].Value).ToArray();

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "SupermarketSystem.sln")))
                return directory.FullName;

        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "SupermarketSystem.sln")))
                return directory.FullName;

        throw new DirectoryNotFoundException("Could not locate SupermarketSystem.sln for the fulfillment/CRM check registry parity tests.");
    }
}
