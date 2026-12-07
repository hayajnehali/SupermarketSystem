using Microsoft.Data.SqlClient;
using PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;
using Xunit;

namespace PhysicalSchema.SqlServer2025.IntegrationTests;

/// <summary>
/// اختبارات SQL Server 2025 لعقود القيود المحلية الصفّية لـ Payments &amp; Refunds (F-47-06)
/// وفق TD-32H §13/§18 و TD-32G §20، مع مطابقة كتالوج sys.check_constraints في كل قاعدة.
/// هذه عقود DDL معزولة تتحقق من سلوك SQL الفعلي؛ لا تمثل نشر مخطط إنتاجي أو EF Core أو migrations.
/// </summary>
public sealed class PaymentRowLocalCheckContractTests
{
    private static readonly Guid CentralUser = Guid.Parse("a3000000-0000-0000-0000-000000000001");
    private static readonly Guid CentralEmployee = Guid.Parse("b3000000-0000-0000-0000-000000000001");
    private static readonly Guid ApprovedMethod = Guid.Parse("b2000000-0000-0000-0000-000000000001");
    private static readonly Guid UnknownMethod = Guid.Parse("b2000000-0000-0000-0000-000000000099");
    private static readonly Guid BranchEmployee = Guid.Parse("b4000000-0000-0000-0000-000000000001");
    private static readonly Guid BranchCommand = Guid.Parse("c4000000-0000-0000-0000-000000000001");

    /// <summary>
    /// الحد الأدنى الموجب 0.001 (أصغر قيمة decimal(18,3)) يُقبل، بينما الصفر والسالب يُرفضان
    /// من CK_PaymentTransactions_Amount_Positive و CK_Refunds_RefundAmount_Positive في كلتا القاعدتين،
    /// وNULL يُرفض من قيد NOT NULL (خطأ 515) قبل أن يصل إلى القيود.
    /// </summary>
    [Fact]
    public async Task Positive_Amount_Checks_Reject_Zero_Negative_And_Null_In_Central_And_Branch()
    {
        await using var central = await SqlServer2025TestDatabase.CreateAsync("CentralPaymentAmountChecks");
        Assert.StartsWith("17.", central.ProductVersion);
        await central.ExecuteAsync(PaymentContractSchemas.Central);
        await SeedCentralPrincipalsAsync(central);

        await central.ExecuteAsync($"""
            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, SourceType, ConfirmationSource, TransactionStatus, Amount)
            VALUES ('e3000000-0000-0000-0000-000000000001', 1, 1, 1, 0.001);

            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId, RequestedByUserId)
            VALUES ('e3000000-0000-0000-0000-000000000002', 1, 1, 0.001, '{CentralEmployee}', NULL);
            """);

        await AssertConstraintViolationAsync(central, """
            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, SourceType, ConfirmationSource, TransactionStatus, Amount)
            VALUES ('e3000000-0000-0000-0000-000000000003', 1, 1, 1, 0);
            """);
        await AssertConstraintViolationAsync(central, """
            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, SourceType, ConfirmationSource, TransactionStatus, Amount)
            VALUES ('e3000000-0000-0000-0000-000000000004', 1, 1, 1, -0.001);
            """);
        await AssertConstraintViolationAsync(central, $"""
            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId, RequestedByUserId)
            VALUES ('e3000000-0000-0000-0000-000000000005', 1, 1, 0, '{CentralEmployee}', NULL);
            """);
        await AssertConstraintViolationAsync(central, $"""
            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId, RequestedByUserId)
            VALUES ('e3000000-0000-0000-0000-000000000006', 1, 1, -0.001, '{CentralEmployee}', NULL);
            """);

        await AssertNotNullViolationAsync(central, """
            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, SourceType, ConfirmationSource, TransactionStatus, Amount)
            VALUES ('e3000000-0000-0000-0000-000000000007', 1, 1, 1, NULL);
            """);
        await AssertNotNullViolationAsync(central, $"""
            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId, RequestedByUserId)
            VALUES ('e3000000-0000-0000-0000-000000000008', 1, 1, NULL, '{CentralEmployee}', NULL);
            """);

        await using var branch = await SqlServer2025TestDatabase.CreateAsync("BranchPaymentAmountChecks");
        Assert.StartsWith("17.", branch.ProductVersion);
        await branch.ExecuteAsync(PaymentContractSchemas.Branch);

        await branch.ExecuteAsync($"""
            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, SourceType, ConfirmationSource, TransactionStatus, Amount)
            VALUES ('e5000000-0000-0000-0000-000000000001', 1, 1, 1, 0.001);

            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId)
            VALUES ('e5000000-0000-0000-0000-000000000002', 1, 1, 0.001, '{BranchEmployee}');

            INSERT INTO payments.RefundExecutions
                (RefundExecutionId, SourceType, RefundAmount, CentralCommandId, ExecutedByEmployeeId)
            VALUES ('e5000000-0000-0000-0000-000000000003', 1, 0.001, NULL, '{BranchEmployee}');
            """);

        await AssertConstraintViolationAsync(branch, """
            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, SourceType, ConfirmationSource, TransactionStatus, Amount)
            VALUES ('e5000000-0000-0000-0000-000000000004', 1, 1, 1, 0);
            """);
        await AssertConstraintViolationAsync(branch, """
            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, SourceType, ConfirmationSource, TransactionStatus, Amount)
            VALUES ('e5000000-0000-0000-0000-000000000005', 1, 1, 1, -0.001);
            """);
        await AssertConstraintViolationAsync(branch, $"""
            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId)
            VALUES ('e5000000-0000-0000-0000-000000000006', 1, 1, 0, '{BranchEmployee}');
            """);
        await AssertConstraintViolationAsync(branch, $"""
            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId)
            VALUES ('e5000000-0000-0000-0000-000000000007', 1, 1, -0.001, '{BranchEmployee}');
            """);
        await AssertConstraintViolationAsync(branch, $"""
            INSERT INTO payments.RefundExecutions
                (RefundExecutionId, SourceType, RefundAmount, CentralCommandId, ExecutedByEmployeeId)
            VALUES ('e5000000-0000-0000-0000-000000000008', 1, 0, NULL, '{BranchEmployee}');
            """);
        await AssertConstraintViolationAsync(branch, $"""
            INSERT INTO payments.RefundExecutions
                (RefundExecutionId, SourceType, RefundAmount, CentralCommandId, ExecutedByEmployeeId)
            VALUES ('e5000000-0000-0000-0000-000000000009', 1, -0.001, NULL, '{BranchEmployee}');
            """);

        await AssertNotNullViolationAsync(branch, $"""
            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId)
            VALUES ('e5000000-0000-0000-0000-000000000010', 1, 1, NULL, '{BranchEmployee}');
            """);
        // RefundStatus إلزامي في Branch (TD-21 §5.1 + TD-32H §13 بعد قرار المالك): إغفاله يُرفض بـ515 قبل أي CHECK.
        await AssertNotNullViolationAsync(branch, $"""
            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundAmount, RequestedByEmployeeId)
            VALUES ('e5000000-0000-0000-0000-000000000012', 1, 1.000, '{BranchEmployee}');
            """);
        await AssertNotNullViolationAsync(branch, $"""
            INSERT INTO payments.RefundExecutions
                (RefundExecutionId, SourceType, RefundAmount, CentralCommandId, ExecutedByEmployeeId)
            VALUES ('e5000000-0000-0000-0000-000000000011', 1, NULL, NULL, '{BranchEmployee}');
            """);
    }

    /// <summary>
    /// CK_PaymentAttempts_AttemptNumber_Positive و CK_PaymentProviderConfigurations_EffectivePeriod_Valid:
    /// 1 يُقبل و0/-1 يُرفضان، ونهاية الفترة NULL أو لاحقة للبداية تُقبل، والمساواة أو القِبل تُرفض.
    /// </summary>
    [Fact]
    public async Task AttemptNumber_And_Provider_EffectivePeriod_Boundaries_Are_Enforced()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralAttemptPeriodBoundaries");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(PaymentContractSchemas.Central);

        await database.ExecuteAsync("""
            INSERT INTO payments.PaymentAttempts (PaymentAttemptId, AttemptNumber, AttemptStatus)
            VALUES ('a4000000-0000-0000-0000-000000000001', 1, 1);

            INSERT INTO payments.PaymentProviderConfigurations
                (PaymentProviderConfigurationId, Environment, EffectiveFromUtc, EffectiveToUtc)
            VALUES
                ('a4000000-0000-0000-0000-000000000002', 1, '2026-01-01T00:00:00', '2026-01-02T00:00:00'),
                ('a4000000-0000-0000-0000-000000000003', 1, '2026-01-01T00:00:00', NULL);
            """);

        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentAttempts (PaymentAttemptId, AttemptNumber, AttemptStatus)
            VALUES ('a4000000-0000-0000-0000-000000000004', 0, 1);
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentAttempts (PaymentAttemptId, AttemptNumber, AttemptStatus)
            VALUES ('a4000000-0000-0000-0000-000000000005', -1, 1);
            """);
        await AssertNotNullViolationAsync(database, """
            INSERT INTO payments.PaymentAttempts (PaymentAttemptId, AttemptNumber, AttemptStatus)
            VALUES ('a4000000-0000-0000-0000-000000000006', NULL, 1);
            """);

        // نهاية مساوية للبداية أو قبلها مرفوضة؛ القيود تفحص الصف الواحد فقط لا التداخل بين الصفوف.
        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentProviderConfigurations
                (PaymentProviderConfigurationId, Environment, EffectiveFromUtc, EffectiveToUtc)
            VALUES ('a4000000-0000-0000-0000-000000000007', 1, '2026-01-01T00:00:00', '2026-01-01T00:00:00');
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentProviderConfigurations
                (PaymentProviderConfigurationId, Environment, EffectiveFromUtc, EffectiveToUtc)
            VALUES ('a4000000-0000-0000-0000-000000000008', 1, '2026-01-01T00:00:00', '2025-12-31T23:59:59.999');
            """);
    }

    /// <summary>
    /// CK_PaymentReconciliationLines_Amounts_NonNegative و CK_PaymentReconciliationLines_DifferenceAmount_Consistent:
    /// الحدود المسموحة (صفر/NULL كما في TD-32H §18) تُقبل، والحد السالب أو فرق غير مطابق يُرفضان.
    /// </summary>
    [Fact]
    public async Task Reconciliation_Line_Amount_Bounds_And_Difference_Arithmetic_Are_Enforced()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralReconciliationLineChecks");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(PaymentContractSchemas.Central);

        await database.ExecuteAsync("""
            INSERT INTO payments.PaymentReconciliationLines
                (PaymentReconciliationLineId, MatchStatus, ResolutionStatus, ProviderAmount, SystemAmount, DifferenceAmount)
            VALUES
                ('a5000000-0000-0000-0000-000000000001', 1, 1, 10.000, 10.000, 0.000),
                ('a5000000-0000-0000-0000-000000000002', 1, 1, 10.000, NULL, 10.000),
                ('a5000000-0000-0000-0000-000000000003', 1, 1, 0.000, NULL, 0.000),
                ('a5000000-0000-0000-0000-000000000004', 1, 1, 10.000, 4.000, 6.000),
                ('a5000000-0000-0000-0000-000000000005', 1, 1, 0.000, 5.000, -5.000);
            """);

        // مبلغ مزود سالب يُرفض حتى لو كان الفرق الحسابي مطابقًا (يُعزل قيد Amounts_NonNegative وحده).
        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentReconciliationLines
                (PaymentReconciliationLineId, MatchStatus, ResolutionStatus, ProviderAmount, SystemAmount, DifferenceAmount)
            VALUES ('a5000000-0000-0000-0000-000000000006', 1, 1, -1.000, NULL, -1.000);
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentReconciliationLines
                (PaymentReconciliationLineId, MatchStatus, ResolutionStatus, ProviderAmount, SystemAmount, DifferenceAmount)
            VALUES ('a5000000-0000-0000-0000-000000000007', 1, 1, 0.000, -1.000, 1.000);
            """);

        // فرق غير مطابق للحساب يُرفض مع بقاء المبالغ ضمن الحدود (يُعزل قيد DifferenceAmount_Consistent وحده).
        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentReconciliationLines
                (PaymentReconciliationLineId, MatchStatus, ResolutionStatus, ProviderAmount, SystemAmount, DifferenceAmount)
            VALUES ('a5000000-0000-0000-0000-000000000008', 1, 1, 10.000, 4.000, 5.000);
            """);
        await AssertConstraintViolationAsync(database, """
            INSERT INTO payments.PaymentReconciliationLines
                (PaymentReconciliationLineId, MatchStatus, ResolutionStatus, ProviderAmount, SystemAmount, DifferenceAmount)
            VALUES ('a5000000-0000-0000-0000-000000000009', 1, 1, 10.000, NULL, 9.000);
            """);

        await AssertNotNullViolationAsync(database, """
            INSERT INTO payments.PaymentReconciliationLines
                (PaymentReconciliationLineId, MatchStatus, ResolutionStatus, ProviderAmount, SystemAmount, DifferenceAmount)
            VALUES ('a5000000-0000-0000-0000-000000000010', 1, 1, NULL, NULL, 0.000);
            """);
        await AssertNotNullViolationAsync(database, """
            INSERT INTO payments.PaymentReconciliationLines
                (PaymentReconciliationLineId, MatchStatus, ResolutionStatus, ProviderAmount, SystemAmount, DifferenceAmount)
            VALUES ('a5000000-0000-0000-0000-000000000011', 1, 1, 1.000, NULL, NULL);
            """);
    }

    /// <summary>
    /// CK_RefundMethodExceptionDecisions_ApprovedRefundMethod_Representation:
    /// Approve=1 يتطلب موافقة طريقة مقبولة، وReject=2 يتطلب غيابها، وطريقة مجهولة تُرفض من المفتاح الخارجي.
    /// </summary>
    [Fact]
    public async Task Refund_Method_Exception_Decision_Requires_Approved_Method_Only_For_Approve()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralRefundDecisionRepresentation");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(PaymentContractSchemas.Central);
        await SeedCentralPrincipalsAsync(database);

        await database.ExecuteAsync($"""
            INSERT INTO payments.RefundMethodExceptionDecisions
                (RefundMethodExceptionDecisionId, Decision, ApprovedRefundMethodId, DecidedByUserId)
            VALUES
                ('a6000000-0000-0000-0000-000000000001', 1, '{ApprovedMethod}', '{CentralUser}'),
                ('a6000000-0000-0000-0000-000000000002', 2, NULL, '{CentralUser}');
            """);

        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.RefundMethodExceptionDecisions
                (RefundMethodExceptionDecisionId, Decision, ApprovedRefundMethodId, DecidedByUserId)
            VALUES ('a6000000-0000-0000-0000-000000000003', 1, NULL, '{CentralUser}');
            """);
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.RefundMethodExceptionDecisions
                (RefundMethodExceptionDecisionId, Decision, ApprovedRefundMethodId, DecidedByUserId)
            VALUES ('a6000000-0000-0000-0000-000000000004', 2, '{ApprovedMethod}', '{CentralUser}');
            """);

        // Approve بمعرّف طريقة غير موجود يُرفض من المفتاح الخارجي لا من تمثيل القرار.
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.RefundMethodExceptionDecisions
                (RefundMethodExceptionDecisionId, Decision, ApprovedRefundMethodId, DecidedByUserId)
            VALUES ('a6000000-0000-0000-0000-000000000005', 1, '{UnknownMethod}', '{CentralUser}');
            """);

        // قرار خارج Allowlist يُرفض؛ القرار NULL يُرفض من NOT NULL.
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.RefundMethodExceptionDecisions
                (RefundMethodExceptionDecisionId, Decision, ApprovedRefundMethodId, DecidedByUserId)
            VALUES ('a6000000-0000-0000-0000-000000000006', 3, NULL, '{CentralUser}');
            """);
        await AssertNotNullViolationAsync(database, $"""
            INSERT INTO payments.RefundMethodExceptionDecisions
                (RefundMethodExceptionDecisionId, Decision, ApprovedRefundMethodId, DecidedByUserId)
            VALUES ('a6000000-0000-0000-0000-000000000007', NULL, NULL, '{CentralUser}');
            """);
    }

    /// <summary>
    /// TD-32G §20: مبلغ RefundExecutions الموجب، وتمثيل CentralCommandId الإلزامي لـ OnlineOrderRefund=2
    /// مع السماح بقيمة NULL أو مملوءة لـ POSRefund=1 وفق سير موافقة الصرف المركزي.
    /// </summary>
    [Fact]
    public async Task Branch_RefundExecution_Amount_And_CentralCommand_Representation_Are_Enforced()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchRefundExecutionChecks");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(PaymentContractSchemas.Branch);

        await database.ExecuteAsync($"""
            INSERT INTO payments.RefundExecutions
                (RefundExecutionId, SourceType, RefundAmount, CentralCommandId, ExecutedByEmployeeId)
            VALUES
                ('a7000000-0000-0000-0000-000000000001', 1, 1.000, NULL, '{BranchEmployee}'),
                ('a7000000-0000-0000-0000-000000000002', 1, 1.000, '{BranchCommand}', '{BranchEmployee}'),
                ('a7000000-0000-0000-0000-000000000003', 2, 1.000, '{BranchCommand}', '{BranchEmployee}');
            """);

        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.RefundExecutions
                (RefundExecutionId, SourceType, RefundAmount, CentralCommandId, ExecutedByEmployeeId)
            VALUES ('a7000000-0000-0000-0000-000000000004', 2, 1.000, NULL, '{BranchEmployee}');
            """);
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.RefundExecutions
                (RefundExecutionId, SourceType, RefundAmount, CentralCommandId, ExecutedByEmployeeId)
            VALUES ('a7000000-0000-0000-0000-000000000005', 3, 1.000, '{BranchCommand}', '{BranchEmployee}');
            """);
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.RefundExecutions
                (RefundExecutionId, SourceType, RefundAmount, CentralCommandId, ExecutedByEmployeeId)
            VALUES ('a7000000-0000-0000-0000-000000000006', 1, 0, NULL, '{BranchEmployee}');
            """);
        await AssertConstraintViolationAsync(database, $"""
            INSERT INTO payments.RefundExecutions
                (RefundExecutionId, SourceType, RefundAmount, CentralCommandId, ExecutedByEmployeeId)
            VALUES ('a7000000-0000-0000-0000-000000000007', 1, -0.001, NULL, '{BranchEmployee}');
            """);
        await AssertNotNullViolationAsync(database, $"""
            INSERT INTO payments.RefundExecutions
                (RefundExecutionId, SourceType, RefundAmount, CentralCommandId, ExecutedByEmployeeId)
            VALUES ('a7000000-0000-0000-0000-000000000008', 1, NULL, NULL, '{BranchEmployee}');
            """);
    }

    /// <summary>
    /// قوائم أكواد الدفع المركزية في TD-32H §13: كل قيمة معتمدة تُقبل، وكل قيمة خارجها تُرفض
    /// من مسمّى القيد الخاص بها فقط.
    /// </summary>
    [Fact]
    public async Task Central_Payment_Code_Allowlists_Accept_Only_The_Approved_Codes()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralPaymentCodeAllowlists");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(PaymentContractSchemas.Central);
        await SeedCentralPrincipalsAsync(database);

        await database.ExecuteAsync($"""
            INSERT INTO payments.PaymentProviders (PaymentProviderId, ProviderStatus, CreatedByUserId)
            VALUES
                ('a8000000-0000-0000-0000-000000000001', 1, '{CentralUser}'),
                ('a8000000-0000-0000-0000-000000000002', 2, '{CentralUser}'),
                ('a8000000-0000-0000-0000-000000000003', 3, '{CentralUser}');

            INSERT INTO payments.PaymentProviderAccounts (PaymentProviderAccountId, Environment)
            VALUES
                ('a8000000-0000-0000-0000-000000000004', 1),
                ('a8000000-0000-0000-0000-000000000005', 2);

            INSERT INTO payments.PaymentProviderConfigurations
                (PaymentProviderConfigurationId, Environment, EffectiveFromUtc, EffectiveToUtc)
            VALUES
                ('a8000000-0000-0000-0000-000000000006', 1, '2026-01-01T00:00:00', NULL),
                ('a8000000-0000-0000-0000-000000000007', 2, '2026-01-01T00:00:00', NULL);

            INSERT INTO payments.PaymentMethods (PaymentMethodId, MethodType, IntegrationMode)
            VALUES
                ('a8000000-0000-0000-0000-000000000008', 1, 1),
                ('a8000000-0000-0000-0000-000000000009', 2, 2);

            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, SourceType, ConfirmationSource, TransactionStatus, Amount)
            VALUES
                ('a8000000-0000-0000-0000-00000000000a', 1, 1, 1, 1.000),
                ('a8000000-0000-0000-0000-00000000000b', 2, 2, 5, 1.000);

            INSERT INTO payments.PaymentAttempts (PaymentAttemptId, AttemptNumber, AttemptStatus)
            VALUES
                ('a8000000-0000-0000-0000-00000000000c', 1, 1),
                ('a8000000-0000-0000-0000-00000000000d', 1, 2),
                ('a8000000-0000-0000-0000-00000000000e', 1, 3),
                ('a8000000-0000-0000-0000-00000000000f', 1, 4),
                ('a8000000-0000-0000-0000-000000000010', 1, 5);

            INSERT INTO payments.PaymentProviderEvents (PaymentProviderEventId, ProcessingStatus)
            VALUES
                ('a8000000-0000-0000-0000-000000000011', 1),
                ('a8000000-0000-0000-0000-000000000012', 2),
                ('a8000000-0000-0000-0000-000000000013', 3),
                ('a8000000-0000-0000-0000-000000000014', 4),
                ('a8000000-0000-0000-0000-000000000015', 5);
            """);

        foreach (var providerStatus in new[] { 0, 4 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.PaymentProviders (PaymentProviderId, ProviderStatus, CreatedByUserId)
                VALUES ('{Guid.NewGuid()}', {providerStatus}, '{CentralUser}');
                """);

        foreach (var environment in new[] { 0, 3 })
        {
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.PaymentProviderAccounts (PaymentProviderAccountId, Environment)
                VALUES ('{Guid.NewGuid()}', {environment});
                """);
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.PaymentProviderConfigurations
                    (PaymentProviderConfigurationId, Environment, EffectiveFromUtc, EffectiveToUtc)
                VALUES ('{Guid.NewGuid()}', {environment}, '2026-01-01T00:00:00', NULL);
                """);
        }

        foreach (var methodType in new[] { 0, 3 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.PaymentMethods (PaymentMethodId, MethodType, IntegrationMode)
                VALUES ('{Guid.NewGuid()}', {methodType}, 1);
                """);

        foreach (var integrationMode in new[] { 0, 3 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.PaymentMethods (PaymentMethodId, MethodType, IntegrationMode)
                VALUES ('{Guid.NewGuid()}', 1, {integrationMode});
                """);

        foreach (var sourceType in new[] { 0, 3 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.PaymentTransactions
                    (PaymentTransactionId, SourceType, ConfirmationSource, TransactionStatus, Amount)
                VALUES ('{Guid.NewGuid()}', {sourceType}, 1, 1, 1.000);
                """);

        foreach (var confirmationSource in new[] { 0, 3 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.PaymentTransactions
                    (PaymentTransactionId, SourceType, ConfirmationSource, TransactionStatus, Amount)
                VALUES ('{Guid.NewGuid()}', 1, {confirmationSource}, 1, 1.000);
                """);

        foreach (var transactionStatus in new[] { 0, 6 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.PaymentTransactions
                    (PaymentTransactionId, SourceType, ConfirmationSource, TransactionStatus, Amount)
                VALUES ('{Guid.NewGuid()}', 1, 1, {transactionStatus}, 1.000);
                """);

        foreach (var attemptStatus in new[] { 0, 6 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.PaymentAttempts (PaymentAttemptId, AttemptNumber, AttemptStatus)
                VALUES ('{Guid.NewGuid()}', 1, {attemptStatus});
                """);

        foreach (var processingStatus in new[] { 0, 6 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.PaymentProviderEvents (PaymentProviderEventId, ProcessingStatus)
                VALUES ('{Guid.NewGuid()}', {processingStatus});
                """);
    }

    /// <summary>
    /// قوائم أكواد الاسترداد والتسويات المركزية في TD-32H §13: القيم المعتمدة تُقبل مع تمثيل القناة
    /// الصحيح، وما خارجها يُرفض من القيد المسمّى.
    /// </summary>
    [Fact]
    public async Task Central_Refund_And_Reconciliation_Code_Allowlists_Accept_Only_The_Approved_Codes()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralRefundReconciliationCodes");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(PaymentContractSchemas.Central);
        await SeedCentralPrincipalsAsync(database);

        await database.ExecuteAsync($"""
            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId, RequestedByUserId)
            VALUES
                ('a9000000-0000-0000-0000-000000000001', 1, 1, 1.000, '{CentralEmployee}', NULL),
                ('a9000000-0000-0000-0000-000000000002', 3, 2, 1.000, '{CentralEmployee}', NULL),
                ('a9000000-0000-0000-0000-000000000003', 4, 7, 1.000, NULL, '{CentralUser}');

            INSERT INTO payments.RefundMethodExceptionRequests
                (RefundMethodExceptionRequestId, RequestStatus, RequestedByEmployeeId)
            VALUES
                ('a9000000-0000-0000-0000-000000000004', 1, '{CentralEmployee}'),
                ('a9000000-0000-0000-0000-000000000005', 2, '{CentralEmployee}'),
                ('a9000000-0000-0000-0000-000000000006', 3, '{CentralEmployee}');

            INSERT INTO payments.RefundMethodExceptionDecisions
                (RefundMethodExceptionDecisionId, Decision, ApprovedRefundMethodId, DecidedByUserId)
            VALUES
                ('a9000000-0000-0000-0000-000000000007', 1, '{ApprovedMethod}', '{CentralUser}'),
                ('a9000000-0000-0000-0000-000000000008', 2, NULL, '{CentralUser}');

            INSERT INTO payments.PaymentReconciliations (PaymentReconciliationId, ReconciliationStatus)
            VALUES
                ('a9000000-0000-0000-0000-000000000009', 1),
                ('a9000000-0000-0000-0000-00000000000a', 2),
                ('a9000000-0000-0000-0000-00000000000b', 3),
                ('a9000000-0000-0000-0000-00000000000c', 4),
                ('a9000000-0000-0000-0000-00000000000d', 5),
                ('a9000000-0000-0000-0000-00000000000e', 6);

            INSERT INTO payments.PaymentReconciliationLines
                (PaymentReconciliationLineId, MatchStatus, ResolutionStatus, ProviderAmount, SystemAmount, DifferenceAmount)
            VALUES
                ('a9000000-0000-0000-0000-00000000000f', 1, 1, 1.000, 1.000, 0.000),
                ('a9000000-0000-0000-0000-000000000010', 2, 2, 1.000, 1.000, 0.000),
                ('a9000000-0000-0000-0000-000000000011', 3, 3, 1.000, 1.000, 0.000),
                ('a9000000-0000-0000-0000-000000000012', 4, 1, 1.000, 1.000, 0.000),
                ('a9000000-0000-0000-0000-000000000013', 5, 1, 1.000, 1.000, 0.000);
            """);

        // SourceType خارج Allowlist يُرفض (يشمل OnlineOrderReturn=2 المحجوز ومرفوضًا).
        foreach (var sourceType in new[] { 0, 2, 5 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.Refunds
                    (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId, RequestedByUserId)
                VALUES ('{Guid.NewGuid()}', {sourceType}, 1, 1.000, '{CentralEmployee}', NULL);
                """);

        // RefundStatus خارج 1..7 يُرفض مع بقاء قناة الطلب صحيحة (يُعزل القيد المسمّى وحده).
        foreach (var refundStatus in new[] { 0, 8 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.Refunds
                    (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId, RequestedByUserId)
                VALUES ('{Guid.NewGuid()}', 1, {refundStatus}, 1.000, '{CentralEmployee}', NULL);
                """);

        foreach (var requestStatus in new[] { 0, 4 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.RefundMethodExceptionRequests
                    (RefundMethodExceptionRequestId, RequestStatus, RequestedByEmployeeId)
                VALUES ('{Guid.NewGuid()}', {requestStatus}, '{CentralEmployee}');
                """);

        foreach (var decision in new[] { 0, 3 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.RefundMethodExceptionDecisions
                    (RefundMethodExceptionDecisionId, Decision, ApprovedRefundMethodId, DecidedByUserId)
                VALUES ('{Guid.NewGuid()}', {decision}, NULL, '{CentralUser}');
                """);

        foreach (var reconciliationStatus in new[] { 0, 7 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.PaymentReconciliations
                    (PaymentReconciliationId, ReconciliationStatus)
                VALUES ('{Guid.NewGuid()}', {reconciliationStatus});
                """);

        foreach (var matchStatus in new[] { 0, 6 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.PaymentReconciliationLines
                    (PaymentReconciliationLineId, MatchStatus, ResolutionStatus, ProviderAmount, SystemAmount, DifferenceAmount)
                VALUES ('{Guid.NewGuid()}', {matchStatus}, 1, 1.000, 1.000, 0.000);
                """);

        foreach (var resolutionStatus in new[] { 0, 4 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.PaymentReconciliationLines
                    (PaymentReconciliationLineId, MatchStatus, ResolutionStatus, ProviderAmount, SystemAmount, DifferenceAmount)
                VALUES ('{Guid.NewGuid()}', 1, {resolutionStatus}, 1.000, 1.000, 0.000);
                """);
    }

    /// <summary>
    /// قوائم Branch POS في TD-32H §13/TD-32G §20: مجموعة فرعية صارمة من Central،
    /// وقيم Central-only مثل OnlineOrder=2 وCentralProviderVerified=2 وOnlineOrderCancellation=4 مرفوضة.
    /// </summary>
    [Fact]
    public async Task Branch_POS_Code_Allowlists_Accept_The_Pos_Subset_And_Reject_Central_Only_Codes()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchPosCodeAllowlists");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(PaymentContractSchemas.Branch);

        await database.ExecuteAsync($"""
            INSERT INTO payments.PaymentMethods (PaymentMethodId, MethodType, IntegrationMode)
            VALUES
                ('ab000000-0000-0000-0000-000000000001', 1, 1),
                ('ab000000-0000-0000-0000-000000000002', 2, 2);

            INSERT INTO payments.PaymentTransactions
                (PaymentTransactionId, SourceType, ConfirmationSource, TransactionStatus, Amount)
            VALUES
                ('ab000000-0000-0000-0000-000000000003', 1, 1, 1, 1.000),
                ('ab000000-0000-0000-0000-000000000004', 1, 1, 2, 1.000),
                ('ab000000-0000-0000-0000-000000000005', 1, 1, 3, 1.000),
                ('ab000000-0000-0000-0000-000000000006', 1, 1, 4, 1.000),
                ('ab000000-0000-0000-0000-000000000007', 1, 1, 5, 1.000);

            INSERT INTO payments.Refunds
                (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId)
            VALUES
                ('ab000000-0000-0000-0000-000000000008', 1, 1, 1.000, '{BranchEmployee}'),
                ('ab000000-0000-0000-0000-000000000009', 3, 7, 1.000, '{BranchEmployee}'),
                ('ab000000-0000-0000-0000-00000000000d', 1, 5, 1.000, '{BranchEmployee}');

            INSERT INTO payments.RefundMethodExceptionRequests
                (RefundMethodExceptionRequestId, RequestStatus, RequestedByEmployeeId)
            VALUES
                ('ab000000-0000-0000-0000-00000000000a', 1, '{BranchEmployee}'),
                ('ab000000-0000-0000-0000-00000000000b', 2, '{BranchEmployee}'),
                ('ab000000-0000-0000-0000-00000000000c', 3, '{BranchEmployee}');
            """);

        foreach (var methodType in new[] { 0, 3 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.PaymentMethods (PaymentMethodId, MethodType, IntegrationMode)
                VALUES ('{Guid.NewGuid()}', {methodType}, 1);
                """);

        foreach (var integrationMode in new[] { 0, 3 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.PaymentMethods (PaymentMethodId, MethodType, IntegrationMode)
                VALUES ('{Guid.NewGuid()}', 1, {integrationMode});
                """);

        // OnlineOrder=2 وCentralProviderVerified=2 مقبولان في Central فقط؛ Branch يرفضهما (مصفوفة تملك مختلفة).
        foreach (var sourceType in new[] { 0, 2, 3 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.PaymentTransactions
                    (PaymentTransactionId, SourceType, ConfirmationSource, TransactionStatus, Amount)
                VALUES ('{Guid.NewGuid()}', {sourceType}, 1, 1, 1.000);
                """);

        foreach (var confirmationSource in new[] { 0, 2, 3 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.PaymentTransactions
                    (PaymentTransactionId, SourceType, ConfirmationSource, TransactionStatus, Amount)
                VALUES ('{Guid.NewGuid()}', 1, {confirmationSource}, 1, 1.000);
                """);

        foreach (var transactionStatus in new[] { 0, 6 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.PaymentTransactions
                    (PaymentTransactionId, SourceType, ConfirmationSource, TransactionStatus, Amount)
                VALUES ('{Guid.NewGuid()}', 1, 1, {transactionStatus}, 1.000);
                """);

        // استرداد POS لا يقبل مصادر Central-only: OnlineOrderReturn=2 وOnlineOrderCancellation=4.
        foreach (var sourceType in new[] { 0, 2, 4 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.Refunds
                    (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId)
                VALUES ('{Guid.NewGuid()}', {sourceType}, 1, 1.000, '{BranchEmployee}');
                """);

        // RefundStatus يقبل 1..7 في Branch بالضبط كما في Central؛0 و8 خارج النطاق يُرفضان بالقيد المسمّى.
        foreach (var refundStatus in new[] { 0, 8 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.Refunds
                    (RefundId, SourceType, RefundStatus, RefundAmount, RequestedByEmployeeId)
                VALUES ('{Guid.NewGuid()}', 1, {refundStatus}, 1.000, '{BranchEmployee}');
                """);

        foreach (var requestStatus in new[] { 0, 4, 5 })
            await AssertConstraintViolationAsync(database, $"""
                INSERT INTO payments.RefundMethodExceptionRequests
                    (RefundMethodExceptionRequestId, RequestStatus, RequestedByEmployeeId)
                VALUES ('{Guid.NewGuid()}', {requestStatus}, '{BranchEmployee}');
                """);
    }

    /// <summary>
    /// كتالوج Central: أسماء sys.check_constraints على جداول payments تطابق عقد TD-32H (25 اسمًا)
    /// بالضبط، وكلها مفعّلة وموثوقة (is_disabled=0 وis_not_trusted=0).
    /// </summary>
    [Fact]
    public async Task Central_Check_Contract_Catalog_Matches_The_Approved_Names_And_Is_Trusted()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("CentralPaymentCheckCatalog");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(PaymentContractSchemas.Central);

        var rows = await database.QueryAsync("""
            SELECT  tableName.name AS TableName,
                    checkConstraint.name AS ConstraintName,
                    checkConstraint.is_disabled AS IsDisabled,
                    checkConstraint.is_not_trusted AS IsNotTrusted
            FROM sys.check_constraints AS checkConstraint
            INNER JOIN sys.tables AS tableName ON tableName.object_id = checkConstraint.parent_object_id
            WHERE SCHEMA_NAME(tableName.schema_id) = 'payments'
            ORDER BY checkConstraint.name;
            """);

        var expected = new[]
        {
            "CK_PaymentAttempts_AttemptNumber_Positive",
            "CK_PaymentAttempts_AttemptStatus_Code",
            "CK_PaymentProviderAccounts_Environment_Code",
            "CK_PaymentProviderConfigurations_EffectivePeriod_Valid",
            "CK_PaymentProviderConfigurations_Environment_Code",
            "CK_PaymentProviderEvents_ProcessingStatus_Code",
            "CK_PaymentReconciliationLines_Amounts_NonNegative",
            "CK_PaymentReconciliationLines_DifferenceAmount_Consistent",
            "CK_PaymentReconciliationLines_MatchStatus_Code",
            "CK_PaymentReconciliationLines_ResolutionStatus_Code",
            "CK_PaymentReconciliations_ReconciliationStatus_Code",
            "CK_PaymentTransactions_Amount_Positive",
            "CK_PaymentTransactions_ConfirmationSource_Code",
            "CK_PaymentTransactions_SourceType_Code",
            "CK_PaymentTransactions_TransactionStatus_Code",
            "CK_PaymentProviders_ProviderStatus_Code",
            "CK_PaymentMethods_IntegrationMode_Code",
            "CK_PaymentMethods_MethodType_Code",
            "CK_RefundMethodExceptionDecisions_ApprovedRefundMethod_Representation",
            "CK_RefundMethodExceptionDecisions_Decision_Code",
            "CK_RefundMethodExceptionRequests_RequestStatus_Code",
            "CK_Refunds_RefundAmount_Positive",
            "CK_Refunds_RefundStatus_Code",
            "CK_Refunds_SourceType_Code",
            "CK_Refunds_RequestedByActor_Representation",
        };

        Assert.Equal(
            expected.OrderBy(name => name, StringComparer.Ordinal),
            rows.Select(row => (string)row["ConstraintName"]!).OrderBy(name => name, StringComparer.Ordinal));

        Assert.All(rows, row =>
        {
            Assert.False(Convert.ToBoolean(row["IsDisabled"]), $"{row["ConstraintName"]} must be enabled.");
            Assert.False(Convert.ToBoolean(row["IsNotTrusted"]), $"{row["ConstraintName"]} must be trusted.");
        });
    }

    /// <summary>
    /// كتالوج Branch: أسماء sys.check_constraints على جداول payments تطابق عقد TD-32H §13/TD-32G §20
    /// (13 اسمًا) بالضبط، وكلها مفعّلة وموثوقة.
    /// </summary>
    [Fact]
    public async Task Branch_Check_Contract_Catalog_Matches_The_Approved_Names_And_Is_Trusted()
    {
        await using var database = await SqlServer2025TestDatabase.CreateAsync("BranchPaymentCheckCatalog");
        Assert.StartsWith("17.", database.ProductVersion);
        await database.ExecuteAsync(PaymentContractSchemas.Branch);

        var rows = await database.QueryAsync("""
            SELECT  tableName.name AS TableName,
                    checkConstraint.name AS ConstraintName,
                    checkConstraint.is_disabled AS IsDisabled,
                    checkConstraint.is_not_trusted AS IsNotTrusted
            FROM sys.check_constraints AS checkConstraint
            INNER JOIN sys.tables AS tableName ON tableName.object_id = checkConstraint.parent_object_id
            WHERE SCHEMA_NAME(tableName.schema_id) = 'payments'
            ORDER BY checkConstraint.name;
            """);

        var expected = new[]
        {
            "CK_PaymentMethods_IntegrationMode_Code",
            "CK_PaymentMethods_MethodType_Code",
            "CK_PaymentTransactions_Amount_Positive",
            "CK_PaymentTransactions_ConfirmationSource_Code",
            "CK_PaymentTransactions_SourceType_Code",
            "CK_PaymentTransactions_TransactionStatus_Code",
            "CK_RefundExecutions_CentralCommandId_Representation",
            "CK_RefundExecutions_RefundAmount_Positive",
            "CK_RefundExecutions_SourceType_Code",
            "CK_RefundMethodExceptionRequests_RequestStatus_Code",
            "CK_Refunds_RefundAmount_Positive",
            "CK_Refunds_RefundStatus_Code",
            "CK_Refunds_SourceType_Code",
        };

        Assert.Equal(
            expected.OrderBy(name => name, StringComparer.Ordinal),
            rows.Select(row => (string)row["ConstraintName"]!).OrderBy(name => name, StringComparer.Ordinal));

        Assert.All(rows, row =>
        {
            Assert.False(Convert.ToBoolean(row["IsDisabled"]), $"{row["ConstraintName"]} must be enabled.");
            Assert.False(Convert.ToBoolean(row["IsNotTrusted"]), $"{row["ConstraintName"]} must be trusted.");
        });
    }

    private static async Task SeedCentralPrincipalsAsync(SqlServer2025TestDatabase database)
    {
        await database.ExecuteAsync($"""
            INSERT INTO auth.Users (UserId) VALUES ('{CentralUser}');
            INSERT INTO org.Employees (EmployeeId) VALUES ('{CentralEmployee}');
            INSERT INTO payments.PaymentMethods (PaymentMethodId, MethodType, IntegrationMode)
            VALUES ('{ApprovedMethod}', 1, 1);
            """);
    }

    /// <summary>
    /// CHECK أو FOREIGN KEY أو PRIMARY KEY/UNIQUE: SQL Server يعيد الخطأ 547 في كل حالات القيد المخالفة.
    /// </summary>
    private static async Task AssertConstraintViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(547, exception.Number);
    }

    /// <summary>
    /// انتهاك قيد NOT NULL: SQL Server يعيد الخطأ 515 قبل وصول القيمة إلى أي CHECK.
    /// </summary>
    private static async Task AssertNotNullViolationAsync(SqlServer2025TestDatabase database, string sql)
    {
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.ExecuteAsync(sql));
        Assert.Equal(515, exception.Number);
    }
}
