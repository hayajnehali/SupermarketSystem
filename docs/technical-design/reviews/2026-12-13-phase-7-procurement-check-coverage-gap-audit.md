# Phase 7 — Focused Procurement CHECK Coverage Gap Audit

**Date:** 2026-12-13  
**Baseline:** `master` at `d8e2af478adf335511ad6c5eb493aebe3e89dbcf`  
**Scope:** F-43-03; TD-32C named Procurement CHECK constraints versus the existing SQL Server 2025 integration-test source.  
**Disposition:** Evidence gap confirmed. This report does not close F-43-03 or approve the physical schema.

## 1. Method

A literal identifier cross-check was run over the `CK_...` names declared/referenced in `docs/technical-design/32c-central-procurement-physical-schema.md` and the following five existing integration-test files:

- `ProcurementRowLocalCheckContractTests.cs`
- `SupplierReturnRowLocalChecksContractTests.cs`
- `ProcurementPayloadContractTests.cs`
- `ProcurementSupplierReturnReceiptFkTests.cs`
- `CentralSupplierReturnBatchProvenanceFkTests.cs`

The TD-32C source contains **77 unique CHECK identifiers**. The five test sources reference **24 unique CHECK identifiers** that also occur in TD-32C. The scan found **53 TD-32C identifiers with no literal reference in those test sources**. This is a source-level coverage audit, not execution evidence. A name absent from these five files could theoretically be covered elsewhere; the search scope is intentionally stated and must not be generalized to the entire repository.

The 24 directly referenced names are not automatically deemed fully verified: each still requires inspection of the test DDL predicate against TD-32C/TD-36/TD-37, positive and negative boundary cases, both applicable database copies, and enabled/trusted metadata.

## 2. TD-32C identifiers without a literal reference in the five scoped test files

- `CK_PurchaseOrderLines_LineTotal_NonNegative`
- `CK_PurchaseOrderLines_OrderedQuantity_Positive`
- `CK_PurchaseOrderLines_UnitPurchasePrice_NonNegative`
- `CK_PurchaseOrders_ApprovalActorTimestamp_Paired`
- `CK_PurchaseOrders_PurchaseOrderStatus_Code`
- `CK_PurchaseReceiptDecisionLines_ApprovedExcessQuantity_NonNegative`
- `CK_PurchaseReceiptDecisionLines_Decision_Code`
- `CK_PurchaseReceiptDecisionLines_RejectedQuantity_Zero`
- `CK_PurchaseReceiptDecisions_DecisionType_Code`
- `CK_PurchaseReceiptDecisions_Decision_Code`
- `CK_PurchaseReceiptLines_AcceptedQuantity_NonNegative`
- `CK_PurchaseReceiptLines_AcceptedQuantity_NotAboveReceived`
- `CK_PurchaseReceiptLines_ExcessQuantity_NonNegative`
- `CK_PurchaseReceiptLines_ReceivedQuantity_Positive`
- `CK_PurchaseReceiptLines_UnitCost_NonNegative`
- `CK_PurchaseReceipts_ApprovalId_OnlyForExceptional`
- `CK_PurchaseReceipts_ExceptionApproval_BeforeSubmission`
- `CK_PurchaseReceipts_ExceptionalReason_Required`
- `CK_PurchaseReceipts_PhysicalReceiptActorTimestamp_Paired`
- `CK_PurchaseReceipts_PhysicalReceipt_RequiredForSubmitted`
- `CK_PurchaseReceipts_ReceiptStatus_Code`
- `CK_PurchaseRequestDecisionLines_ApprovedQuantity_Valid`
- `CK_PurchaseRequestDecisionLines_LineDecision_Code`
- `CK_PurchaseRequestDecisions_Decision_Code`
- `CK_PurchaseRequestLines_RequestedQuantity_Positive`
- `CK_PurchaseRequests_RequestStatus_Code`
- `CK_SupplierInvoiceDiscrepancies_DiscrepancyType_Code`
- `CK_SupplierInvoiceDiscrepancies_ResolutionFields_Paired`
- `CK_SupplierInvoiceDiscrepancies_ResolutionStatus_Code`
- `CK_SupplierInvoiceDueDates_DueAmount_Positive`
- `CK_SupplierInvoiceLines_InvoicedQuantity_Positive`
- `CK_SupplierInvoiceLines_LineAmount_NonNegative`
- `CK_SupplierInvoiceLines_UnitPrice_NonNegative`
- `CK_SupplierInvoiceMatchLines_MatchStatus_Code`
- `CK_SupplierInvoiceMatchLines_MatchedQuantity_Positive`
- `CK_SupplierInvoiceMatchLines_MatchedUnitPrice_NonNegative`
- `CK_SupplierInvoiceMatchLines_POReceiptLine_Required`
- `CK_SupplierInvoices_ApprovalActorTimestamp_Paired`
- `CK_SupplierInvoices_InvoiceStatus_Code`
- `CK_SupplierInvoices_Subtotal_NonNegative`
- `CK_SupplierInvoices_TotalAmount_Positive`
- `CK_SupplierPayments_OtherApproved_ExternalReference_Required`
- `CK_SupplierPayments_PaymentMethod_Code`
- `CK_SupplierPayments_PaymentStatus_Code`
- `CK_SupplierProductIdentifiers_AtLeastOneIdentifier`
- `CK_SupplierProductPrices_EffectivePeriod_Valid`
- `CK_SupplierProductPrices_UnitPurchasePrice_NonNegative`
- `CK_SupplierProductTerms_EffectivePeriod_Valid`
- `CK_SupplierReturnEvents_EventType_Code`
- `CK_SupplierReturnTerms_CompensationMethod_Code`
- `CK_SupplierReturnTerms_TransportCostResponsibility_Code`
- `CK_SupplierReturns_ReturnStatus_Code`
- `CK_Suppliers_SupplierStatus_Code`

## 3. Required closure work for F-43-03

1. Search the complete integration-test project for every identifier above before adding duplicate tests; record any coverage found outside the five-file scope.
2. For every remaining uncovered identifier, compare the exact predicate in TD-32C with TD-36 and TD-37. Resolve any predicate or owning-database mismatch before writing a test.
3. Add direct SQL Server 2025 positive and negative contract cases for each row-local predicate, including NULL/paired-field boundaries and exact numeric/status boundaries where applicable.
4. Execute each applicable contract against Central and Branch copies. Do not duplicate a test for a Central-only or Branch-only table; record the authoritative owner database explicitly.
5. Assert exact constraint names and `is_disabled = 0` / `is_not_trusted = 0` in SQL Server catalog metadata.
6. Keep aggregate quantity caps, invoice matching, payment allocation, supplier returnable-quantity concurrency and other cross-row rules as Application/transaction tests. Do not misrepresent a row-local CHECK as proof of aggregate concurrency safety.
7. Update TD-43 and TD-52 only after the complete test suite passes on SQL Server 2025 and CI.

## 4. Other Phase 7 blockers retained

This focused audit does not change the existing readiness disposition:

- F-41-02 remains partial: the filtered unique index proves at-most-one active snapshot, while post-activation exactly-one, atomic publication/rollback and concurrency require transaction/runtime evidence.
- TD-32I and TD-32J remain implementation baselines pending final cross-schema reconciliation/sign-off.
- TD-32K remains an approved bilingual direction pending full Central/Branch reconciliation and SQL contract evidence; EF Core materialization remains deferred until after schema approval.
- TD-32L remains Draft pending detailed reconciliation against TD-13, TD-14, TD-32C, TD-32E and TD-32M.
- The 226-table row-by-row package review and separate Central/Branch owner approvals remain mandatory.

## 5. Gate

**F-43-03 remains OPEN.** This audit identifies a concrete test-coverage gap and the exact identifiers to investigate. It does not create tests, claim SQL Server execution, close any finding, or grant schema approval. No EF Core, DbContext, DDL or migration work is authorized by this report.
