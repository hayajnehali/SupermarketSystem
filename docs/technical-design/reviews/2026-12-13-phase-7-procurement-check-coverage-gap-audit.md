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


## 6. Expanded repository test-source search — 2026-12-13

After the focused audit was merged in PR #324, the search was expanded beyond the original five-file scope using GitHub's repository code index, restricted to `path:tests`:

- A broad `CK_` search returned 26 indexed test/source files, including the Procurement row-local and payload tests, SupplierReturn row-local tests, Architecture tests, and other module CHECK contract/registry tests.
- A Procurement-specific `CK_Purchase` search returned only `ProcurementRowLocalCheckContractTests.cs` and `ProcurementPayloadContractTests.cs`.
- A Supplier-specific `CK_Supplier` search returned `ProcurementPayloadContractTests.cs`, `ProcurementRowLocalCheckContractTests.cs`, `SupplierReturnRowLocalChecksContractTests.cs`, and the generic Architecture test source.
- Searches for `CK_PurchaseReceipt` and `CK_PurchaseRequest` returned no test-source matches. `CK_SupplierInvoice` returned only the generic Architecture test source; `CK_SupplierProduct` returned only ProcurementPayloadContractTests.

This expanded index search supports the conclusion that the previously listed receipt/request/invoice row-local predicates do not have dedicated named SQL Server contract references in the indexed test sources. It is still a code-index search, not an execution result or a substitute for a local complete-project grep/build. It also does not establish that a generic payload or architecture test executes the corresponding SQL predicate.

**Updated disposition:** the 53 identifiers remain candidates for missing direct SQL contract tests; the search did not identify additional dedicated Procurement CHECK contract files that would close the gap. Before adding tests, perform a reproducible full checkout search and classify each identifier by owning database (Central, Branch, or synchronized copies), then compare exact TD-32C/TD-36/TD-37 predicates. F-43-03 remains OPEN.

## 8. Final expanded repository reconciliation — 2026-12-15

The earlier 24/77 versus 53/77 result was limited to five named test files and must not be treated as the repository-wide result. A complete recursive test-project inventory and literal identifier reconciliation was performed against the current master sources and the tests added by PRs #327 and #328.

**Current source-level result: 77/77 unique TD-32C CHECK identifiers are referenced by SQL Server 2025 integration-test sources.** Coverage is distributed across:

- `ProcurementRowLocalCheckContractTests`: 11 identifiers.
- `ProcurementPayloadContractTests`: 6 identifiers.
- `ProcurementNumericCodeCheckContractTests`: 22 identifiers.
- `ProcurementReceiptRowCheckContractTests`: 19 identifiers (PR #327).
- `ProcurementRemainingRowCheckContractTests`: 21 identifiers (PR #328).
- `SupplierReturnRowLocalChecksContractTests`: 8 identifiers.

The sets overlap; the union is exactly the 77 unique names declared in TD-32C. No TD-32C CHECK identifier is left without a test-source reference, and no unmatched CHECK identifier was found in the test-source union. The two FK-only Procurement tests are not counted as CHECK coverage.

The numeric-code contract test was strengthened in this work package to:
- test every allowed value and reject 0, the first value above the allowlist, and 255;
- preserve nullable semantics for `SupplierReturnTerms.TransportCostResponsibility` and `SupplierReturnTerms.CompensationMethod`, explicitly accepting NULL and rejecting invalid non-NULL values;
- assert each named constraint exists and is enabled/trusted for each authoritative or synchronized owner database.

The existing row-local contract tests include positive and negative cases and enabled/trusted catalog checks. Shared Branch/Central copies are exercised independently where specified; Central-only predicates remain Central-only. A new Architecture test (`Every_TD32C_procurement_check_must_be_covered_by_a_SQL_Server_2025_test_source`) now asserts the exact 77-name inventory and set equality against those six test sources, preventing silent loss of source coverage. Existing Architecture tests enforce TD-32C source CHECK names against TD-36 and TD-37, and the numeric predicate parity test compares approved numeric values to TD-34 and the physical source.

**Disposition:** the source-coverage gap identified by the original scoped audit is resolved at the test-source level. The strengthened nullable/255 numeric cases passed PR #330 SQL Server 2025 CI (107/107 Physical Schema tests); the exact 77-name Architecture coverage guard also passed (42/42). Aggregate invoice/payment/return caps, transaction boundaries and concurrency remain separate Application/runtime obligations; this CHECK finding does not claim those behaviors are proven. F-43-03 is evidence-complete for its named row-local CHECK scope, but is not formally closed until the whole Central/Branch package closure and owner sign-off.