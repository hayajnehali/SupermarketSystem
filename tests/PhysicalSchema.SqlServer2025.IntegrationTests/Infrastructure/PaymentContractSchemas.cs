namespace PhysicalSchema.SqlServer2025.IntegrationTests.Infrastructure;

/// <summary>
/// عقود DDL المعزولة لمطابقة الفيزيائية المعتمدة لـ Payments &amp; Refunds في كل قاعدة (F-47-05 و F-47-06).
/// هذه النصوص تمثل الأعمدة والقيود المحلية المعتمدة في TD-32H و TD-32G فقط، وليست شكل الجداول الكامل،
/// ولا تمثل نشر أي مخطط إنتاجي أو تفعيل EF Core أو migrations.
/// </summary>
internal static class PaymentContractSchemas
{
    /// <summary>
    /// Central: مصفوفة ممثلين محليّة إلى auth.Users و org.Employees مع NO ACTION، وقيود TD-32H §13 / §18.
    /// </summary>
    public const string Central = """
        EXEC(N'CREATE SCHEMA auth;');
        EXEC(N'CREATE SCHEMA org;');
        EXEC(N'CREATE SCHEMA payments;');

        CREATE TABLE auth.Users
        (
            UserId uniqueidentifier NOT NULL CONSTRAINT PK_Users PRIMARY KEY
        );

        CREATE TABLE org.Employees
        (
            EmployeeId uniqueidentifier NOT NULL CONSTRAINT PK_Employees PRIMARY KEY
        );

        CREATE TABLE payments.PaymentProviders
        (
            PaymentProviderId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentProviders PRIMARY KEY,
            ProviderStatus tinyint NOT NULL,
            CreatedByUserId uniqueidentifier NOT NULL,
            CONSTRAINT CK_PaymentProviders_ProviderStatus_Code CHECK (ProviderStatus IN (1,2,3)),
            CONSTRAINT FK_PaymentProviders_Users_CreatedByUserId
                FOREIGN KEY (CreatedByUserId) REFERENCES auth.Users (UserId) ON DELETE NO ACTION
        );

        CREATE TABLE payments.PaymentProviderAccounts
        (
            PaymentProviderAccountId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentProviderAccounts PRIMARY KEY,
            Environment tinyint NOT NULL,
            CONSTRAINT CK_PaymentProviderAccounts_Environment_Code CHECK (Environment IN (1,2))
        );

        CREATE TABLE payments.PaymentProviderConfigurations
        (
            PaymentProviderConfigurationId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentProviderConfigurations PRIMARY KEY,
            Environment tinyint NOT NULL,
            EffectiveFromUtc datetime2(3) NOT NULL,
            EffectiveToUtc datetime2(3) NULL,
            CONSTRAINT CK_PaymentProviderConfigurations_Environment_Code CHECK (Environment IN (1,2)),
            CONSTRAINT CK_PaymentProviderConfigurations_EffectivePeriod_Valid
                CHECK (EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc)
        );

        CREATE TABLE payments.PaymentMethods
        (
            PaymentMethodId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentMethods PRIMARY KEY,
            MethodType tinyint NOT NULL,
            IntegrationMode tinyint NOT NULL,
            CONSTRAINT CK_PaymentMethods_MethodType_Code CHECK (MethodType IN (1,2)),
            CONSTRAINT CK_PaymentMethods_IntegrationMode_Code CHECK (IntegrationMode IN (1,2))
        );

        CREATE TABLE payments.PaymentTransactions
        (
            PaymentTransactionId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentTransactions PRIMARY KEY,
            SourceType tinyint NOT NULL,
            ConfirmationSource tinyint NOT NULL,
            TransactionStatus tinyint NOT NULL,
            Amount decimal(18,3) NOT NULL,
            ConfirmedByEmployeeId uniqueidentifier NULL,
            CONSTRAINT CK_PaymentTransactions_SourceType_Code CHECK (SourceType IN (1,2)),
            CONSTRAINT CK_PaymentTransactions_ConfirmationSource_Code CHECK (ConfirmationSource IN (1,2)),
            CONSTRAINT CK_PaymentTransactions_TransactionStatus_Code CHECK (TransactionStatus IN (1,2,3,4,5)),
            CONSTRAINT CK_PaymentTransactions_Amount_Positive CHECK (Amount > 0),
            CONSTRAINT FK_PaymentTransactions_Employees_ConfirmedByEmployeeId
                FOREIGN KEY (ConfirmedByEmployeeId) REFERENCES org.Employees (EmployeeId) ON DELETE NO ACTION
        );

        CREATE TABLE payments.PaymentAttempts
        (
            PaymentAttemptId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentAttempts PRIMARY KEY,
            AttemptNumber int NOT NULL,
            AttemptStatus tinyint NOT NULL,
            CONSTRAINT CK_PaymentAttempts_AttemptNumber_Positive CHECK (AttemptNumber > 0),
            CONSTRAINT CK_PaymentAttempts_AttemptStatus_Code CHECK (AttemptStatus IN (1,2,3,4,5))
        );

        CREATE TABLE payments.PaymentProviderEvents
        (
            PaymentProviderEventId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentProviderEvents PRIMARY KEY,
            ProcessingStatus tinyint NOT NULL,
            CONSTRAINT CK_PaymentProviderEvents_ProcessingStatus_Code CHECK (ProcessingStatus IN (1,2,3,4,5))
        );

        CREATE TABLE payments.Refunds
        (
            RefundId uniqueidentifier NOT NULL CONSTRAINT PK_Refunds PRIMARY KEY,
            SourceType tinyint NOT NULL,
            RefundStatus tinyint NOT NULL,
            RefundAmount decimal(18,3) NOT NULL,
            RequestedByEmployeeId uniqueidentifier NULL,
            RequestedByUserId uniqueidentifier NULL,
            CONSTRAINT CK_Refunds_SourceType_Code CHECK (SourceType IN (1,3,4)),
            CONSTRAINT CK_Refunds_RefundStatus_Code CHECK (RefundStatus IN (1,2,3,4,5,6,7)),
            CONSTRAINT CK_Refunds_RefundAmount_Positive CHECK (RefundAmount > 0),
            CONSTRAINT CK_Refunds_RequestedByActor_Representation CHECK
            (
                (SourceType IN (1,3) AND RequestedByEmployeeId IS NOT NULL AND RequestedByUserId IS NULL)
                OR (SourceType = 4 AND RequestedByEmployeeId IS NULL AND RequestedByUserId IS NOT NULL)
            ),
            CONSTRAINT FK_Refunds_Employees_RequestedByEmployeeId
                FOREIGN KEY (RequestedByEmployeeId) REFERENCES org.Employees (EmployeeId) ON DELETE NO ACTION,
            CONSTRAINT FK_Refunds_Users_RequestedByUserId
                FOREIGN KEY (RequestedByUserId) REFERENCES auth.Users (UserId) ON DELETE NO ACTION
        );

        CREATE TABLE payments.RefundMethodExceptionRequests
        (
            RefundMethodExceptionRequestId uniqueidentifier NOT NULL CONSTRAINT PK_RefundMethodExceptionRequests PRIMARY KEY,
            RequestStatus tinyint NOT NULL,
            RequestedByEmployeeId uniqueidentifier NOT NULL,
            CONSTRAINT CK_RefundMethodExceptionRequests_RequestStatus_Code CHECK (RequestStatus IN (1,2,3)),
            CONSTRAINT FK_RefundMethodExceptionRequests_Employees_RequestedByEmployeeId
                FOREIGN KEY (RequestedByEmployeeId) REFERENCES org.Employees (EmployeeId) ON DELETE NO ACTION
        );

        CREATE TABLE payments.RefundMethodExceptionDecisions
        (
            RefundMethodExceptionDecisionId uniqueidentifier NOT NULL CONSTRAINT PK_RefundMethodExceptionDecisions PRIMARY KEY,
            Decision tinyint NOT NULL,
            ApprovedRefundMethodId uniqueidentifier NULL,
            DecidedByUserId uniqueidentifier NOT NULL,
            CONSTRAINT CK_RefundMethodExceptionDecisions_Decision_Code CHECK (Decision IN (1,2)),
            CONSTRAINT CK_RefundMethodExceptionDecisions_ApprovedRefundMethod_Representation CHECK
                ((Decision = 1 AND ApprovedRefundMethodId IS NOT NULL) OR (Decision = 2 AND ApprovedRefundMethodId IS NULL)),
            CONSTRAINT FK_RefundMethodExceptionDecisions_PaymentMethods_ApprovedRefundMethodId
                FOREIGN KEY (ApprovedRefundMethodId) REFERENCES payments.PaymentMethods (PaymentMethodId) ON DELETE NO ACTION,
            CONSTRAINT FK_RefundMethodExceptionDecisions_Users_DecidedByUserId
                FOREIGN KEY (DecidedByUserId) REFERENCES auth.Users (UserId) ON DELETE NO ACTION
        );

        CREATE TABLE payments.PaymentReconciliations
        (
            PaymentReconciliationId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentReconciliations PRIMARY KEY,
            ReconciliationStatus tinyint NOT NULL,
            ReviewedByUserId uniqueidentifier NULL,
            CONSTRAINT CK_PaymentReconciliations_ReconciliationStatus_Code CHECK (ReconciliationStatus IN (1,2,3,4,5,6)),
            CONSTRAINT FK_PaymentReconciliations_Users_ReviewedByUserId
                FOREIGN KEY (ReviewedByUserId) REFERENCES auth.Users (UserId) ON DELETE NO ACTION
        );

        CREATE TABLE payments.PaymentReconciliationLines
        (
            PaymentReconciliationLineId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentReconciliationLines PRIMARY KEY,
            MatchStatus tinyint NOT NULL,
            ResolutionStatus tinyint NOT NULL,
            ProviderAmount decimal(18,3) NOT NULL,
            SystemAmount decimal(18,3) NULL,
            DifferenceAmount decimal(18,3) NOT NULL,
            CONSTRAINT CK_PaymentReconciliationLines_MatchStatus_Code CHECK (MatchStatus IN (1,2,3,4,5)),
            CONSTRAINT CK_PaymentReconciliationLines_ResolutionStatus_Code CHECK (ResolutionStatus IN (1,2,3)),
            CONSTRAINT CK_PaymentReconciliationLines_Amounts_NonNegative
                CHECK (ProviderAmount >= 0 AND (SystemAmount IS NULL OR SystemAmount >= 0)),
            CONSTRAINT CK_PaymentReconciliationLines_DifferenceAmount_Consistent
                CHECK (DifferenceAmount = ProviderAmount - COALESCE(SystemAmount, 0))
        );
        """;

    /// <summary>
    /// Branch: هوية الموظف ارتباطية بدون أي مفتاح خارجي محلي (TD-32H §17.5 / TD-32G §18.2)،
    /// وقيود TD-32H §13 و TD-32G §20 الخاصة بPOS.
    /// </summary>
    public const string Branch = """
        EXEC(N'CREATE SCHEMA payments;');

        CREATE TABLE payments.PaymentMethods
        (
            PaymentMethodId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentMethods PRIMARY KEY,
            MethodType tinyint NOT NULL,
            IntegrationMode tinyint NOT NULL,
            CONSTRAINT CK_PaymentMethods_MethodType_Code CHECK (MethodType IN (1,2)),
            CONSTRAINT CK_PaymentMethods_IntegrationMode_Code CHECK (IntegrationMode IN (1,2))
        );

        CREATE TABLE payments.PaymentTransactions
        (
            PaymentTransactionId uniqueidentifier NOT NULL CONSTRAINT PK_PaymentTransactions PRIMARY KEY,
            SourceType tinyint NOT NULL,
            ConfirmationSource tinyint NOT NULL,
            TransactionStatus tinyint NOT NULL,
            Amount decimal(18,3) NOT NULL,
            ConfirmedByEmployeeId uniqueidentifier NULL,
            CONSTRAINT CK_PaymentTransactions_SourceType_Code CHECK (SourceType IN (1)),
            CONSTRAINT CK_PaymentTransactions_ConfirmationSource_Code CHECK (ConfirmationSource IN (1)),
            CONSTRAINT CK_PaymentTransactions_TransactionStatus_Code CHECK (TransactionStatus IN (1,2,3,4,5)),
            CONSTRAINT CK_PaymentTransactions_Amount_Positive CHECK (Amount > 0)
        );

        CREATE TABLE payments.Refunds
        (
            RefundId uniqueidentifier NOT NULL CONSTRAINT PK_Refunds PRIMARY KEY,
            SourceType tinyint NOT NULL,
            RefundStatus tinyint NOT NULL,
            RefundAmount decimal(18,3) NOT NULL,
            RequestedByEmployeeId uniqueidentifier NOT NULL,
            CONSTRAINT CK_Refunds_SourceType_Code CHECK (SourceType IN (1,3)),
            CONSTRAINT CK_Refunds_RefundStatus_Code CHECK (RefundStatus IN (1,2,3,4,5,6,7)),
            CONSTRAINT CK_Refunds_RefundAmount_Positive CHECK (RefundAmount > 0)
        );

        CREATE TABLE payments.RefundMethodExceptionRequests
        (
            RefundMethodExceptionRequestId uniqueidentifier NOT NULL CONSTRAINT PK_RefundMethodExceptionRequests PRIMARY KEY,
            RequestStatus tinyint NOT NULL,
            RequestedByEmployeeId uniqueidentifier NOT NULL,
            CONSTRAINT CK_RefundMethodExceptionRequests_RequestStatus_Code CHECK (RequestStatus IN (1,2,3))
        );

        CREATE TABLE payments.RefundExecutions
        (
            RefundExecutionId uniqueidentifier NOT NULL CONSTRAINT PK_RefundExecutions PRIMARY KEY,
            SourceType tinyint NOT NULL,
            RefundAmount decimal(18,3) NOT NULL,
            CentralCommandId uniqueidentifier NULL,
            ExecutedByEmployeeId uniqueidentifier NOT NULL,
            CONSTRAINT CK_RefundExecutions_SourceType_Code CHECK (SourceType IN (1,2)),
            CONSTRAINT CK_RefundExecutions_RefundAmount_Positive CHECK (RefundAmount > 0),
            CONSTRAINT CK_RefundExecutions_CentralCommandId_Representation
                CHECK ((SourceType = 2 AND CentralCommandId IS NOT NULL) OR SourceType = 1)
        );
        """;
}
