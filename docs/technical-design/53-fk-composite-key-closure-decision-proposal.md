# TD-53 — Central/Branch FK and Composite-Key Closure Decision Proposal

**Date:** 2026-12-05  
**Baseline:** TD-52 global closure ledger; TD-41 through TD-51 bounded audit reports.  
**Purpose:** Propose consistent resolutions for the 28 FK/composite-key/typed-source findings in TD-52 workstream A.  
**Status:** Recommendation only. No physical schema change, new column, new table, FK, index or migration is approved by this proposal.

## 1. Decision principles

1. **Same-database ownership:** when both rows are persisted in the same database and share a lifecycle, prefer an explicit local FK with `ON DELETE NO ACTION`. Use composite alternate keys/FKs when the relationship must prove the same Branch, parent, product, unit, customer, order, account or request.
2. **Central/Branch boundary:** never create cross-database FKs. Keep source GUIDs as typed correlation data, authenticated by SourceBranchId/BranchId and OperationId, and validate atomically at the owning Application/Worker boundary.
3. **Polymorphic source IDs:** a `SourceType + SourceId` pair is not a universal FK. Define a closed source-type-to-table/key map, reject unsupported types, and validate the exact target in the same transaction. Use separate typed FK columns only when the approved physical shape justifies them.
4. **Actor identities:** Central actors guaranteed to be Central users should reference Central `auth.Users` locally with NO ACTION. Branch employee actors are validated against the active Branch access/session snapshot and remain source-correlation GUIDs in Central copies; do not invent a Branch `org.Employees` FK. Generic Audit ActorId remains polymorphic and has no universal auth.Users FK.
5. **Composite-key design:** every composite FK requires a matching unique alternate key on the referenced columns. Avoid redundant columns unless they are required to enforce an invariant that cannot otherwise be expressed relationally.
6. **No silent shape changes:** any added column/table or changed ownership/cardinality must be explicitly approved before updating TD-13/TD-14/TD-15–TD-32 physical contracts.

## 2. Recommended disposition for all 28 FK workstream findings

| Finding | Recommended resolution | Shape impact / approval |
|---|---|---|
| F-41-01 | Add same-snapshot composite FKs from BranchEmployeeSessions to the approved BranchAccessSnapshot employee and device membership keys: (BranchAccessSnapshotId, EmployeeId) and (BranchAccessSnapshotId, DeviceId). Ensure the membership tables expose matching unique alternate keys. | No new column expected; verify exact member-table keys in TD-32D. |
| F-41-03 | Add the omitted BranchEmployeeSessions dependencies to TD-14; distinguish local Branch membership FKs from Central/Branch source correlations. | Documentation/relationship matrix only. |
| F-42-01 | Add Central-local NO ACTION FKs for Product Catalog actor columns that are guaranteed Central users; Branch projection actor GUIDs remain source provenance, not Branch user FKs. | No new column expected; enumerate fields in TD-32B. |
| F-43-01 | Treat SupplierReturns.PurchaseReceiptId as a Central-local FK only if the referenced PurchaseReceipt is Central-owned in the same database. Branch-origin receipt facts remain typed GUID correlations; do not FK across databases. | Confirm owner and exact target in TD-32C before adding the local FK. |
| F-44-01 | Complete Branch-local FKs to the approved Product and ProductUnit projections. Where a dependent references both, use the exact (ProductId, ProductUnitId) alternate key, not independent FKs that permit a mismatched unit. | Add/verify alternate keys only; no cross-database FK. |
| F-44-02 | Define InventoryBatches alternate key (InventoryBatchId, ProductId, ProductUnitId) and use composite FKs from balances/movement dependents that carry the tuple. If a dependent does not carry ProductId/ProductUnitId, either add integrity columns or retain a documented transaction-only validation boundary. | Helper columns are a schema-shape change and require approval where needed. |
| F-45-01 | Enumerate Branch-local FKs for ProductPrices, PromotionConditions/Rewards, Coupons and quota projections to the exact local Product Catalog/Pricing parents. Keep Central source IDs as correlation in Branch copies. | Prefer existing projected IDs; approve any missing helper columns separately. |
| F-45-03 | Keep redemption source references typed by a closed SourceType map. For each value define the exact transaction/order/invoice source table and key, ownership by channel, and atomic validation. No universal FK to a polymorphic SourceId. | Documentation/application contract; separate FK columns only by later approval. |
| F-45-05 | Add Central-local NO ACTION auth.Users FKs for Central Pricing/Promotion actor columns. Branch copies preserve the original Central actor GUID as source provenance only. | No new column expected; enumerate all actor fields. |
| F-46-01 | Add optional Branch-local NO ACTION FKs from SalesReturnDispositions.InventoryMovementId to InventoryMovements and InventoryQuarantineId to InventoryQuarantines where those Branch tables are persisted. Keep InventoryDisposalRequestId as a Central command/correlation GUID. | No cross-database FK; verify exact inventory keys. |
| F-46-02 | For every Central POS history projection, define source identity (SourceBranchId, SourceRecordId) or the approved stable-source-PK equivalent, enforce its unique key, then add local Central child-to-parent composite FKs. Never point Central FK to a Branch source row. | May require per-table source columns/alternate keys; approve any new columns. |
| F-46-05 | Reuse TD-44 F-44-02's `AK_InventoryBatches_Batch_Product_Unit`. Add `SalesInvoiceBatchIssues.ProductId/ProductUnitId` and alternate key `(SalesInvoiceLineId, ProductId, ProductUnitId)` so composite FKs prove both invoice-line and batch tuple equality. For `CompositeSaleComponentIssues`, use its existing `(ComponentProductId, ComponentProductUnitId)` with `InventoryBatchId` as a composite FK to the InventoryBatches alternate key. Add `SalesReturnBatchAllocations.OriginalSalesInvoiceLineId` and composite FKs from `(SalesReturnLineId, OriginalSalesInvoiceLineId)` and `(SalesInvoiceBatchIssueId, OriginalSalesInvoiceLineId)` to their matching alternate keys. Central uses SourceBranchId-scoped local composite keys and preserves Branch source GUIDs. | **Owner approved 2026-12-05; incorporated in TD-20, TD-32G, TD-32L and TD-14.** Three helper columns are part of the approved physical design. SQL Server 2025 (17.x) positive/negative Branch and Central projection tests passed in PR #273. |
| F-46-06 | Add required Branch-local NO ACTION FK from SalePaymentAllocations.PaymentTransactionId to Branch PaymentTransactions. TD-20 already defines the dependent column as NOT NULL; Branch creates PaymentTransactions rows for cash and independent electronic terminal tenders. Central also stores synchronized POS PaymentTransactions history; its source identity key and local SalePaymentAllocations FK are deferred to F-47-02. PaymentMethodId FK parity is reconciled once under F-47-01. | No new column; required local FK only. Implemented in TD-32G and validated on SQL Server 2025 in PR #273, including missing-parent, NULL and NO ACTION delete rejection. |
| F-47-01 | Apply PaymentMethods local FK parity to PaymentTransactions, Refunds original/refund method roles and RefundMethodExceptionRequests/Decisions. Central targets Central PaymentMethods; Branch targets only its approved local projection. | Local NO ACTION FKs; align with F-46-06 and do not duplicate policy. |
| F-47-02 | Define SourceType-to-source-table mappings for PaymentTransactions, Refunds and RefundLines. Use local FKs only for same-database source rows; otherwise preserve typed GUID correlation and validate through the owning workflow. | No universal polymorphic FK; add typed FKs only if explicitly approved. |
| F-47-03 | For non-NULL PaymentReconciliationLines.PaymentTransactionId, prefer a Central-local FK to the Central PaymentTransactions authority/projection. Unmatched provider rows remain NULL and retain ProviderTransactionReference as reconciliation evidence. | Local nullable NO ACTION FK; verify Central projection identity first. |
| F-47-05 | Add Central-local auth.Users FKs for Central PaymentProviders, PaymentReconciliations and RefundMethodExceptionDecisions actors. Validate Branch employee actors through BranchAccessSnapshot and preserve them as source correlation in Central copies. Resolve Refunds.RequestedByUserId with channel-specific actor semantics; do not treat Branch employees as Central users. | If one column represents two actor namespaces, an ActorKind/ActorReference split is a schema-shape proposal requiring approval. |
| F-48-01 | Add optional Branch-local NO ACTION FKs from DeliveryReturnInspections.InventoryMovementId and InventoryQuarantineId to the exact Branch inventory rows. | No cross-database FK; verify keys and optionality. |
| F-48-02 | Add composite alternate keys/FKs proving: Area belongs to City; FulfillmentTask belongs to the Order's assigned Branch; notification/dispute CustomerId matches the Order customer; OrderCancellationDecisionLine references a line from the same Order as its decision. | Add missing tuple columns only where the existing row cannot express the parent tuple; explicit approval required. |
| F-49-01 | Add Central-local FK from LoyaltyPointTransactions.LoyaltyAccountId to LoyaltyAccounts and a closed SourceType map for the source event. | Local FK plus typed source contract. |
| F-49-02 | Add LoyaltyAccountId to LoyaltyPointLotAllocations and composite FKs to both the referenced LoyaltyPointLot and LoyaltyPointTransaction so all three rows belong to the same account. | **New column and composite keys; explicit owner approval required before TD-22/TD-32I changes.** |
| F-49-03 | Add composite keys proving CustomerId matches the referenced Order/Complaint and that ComplaintAssignments refer to an assignment/complaint pair with the same customer. | Helper CustomerId columns may be required; approve before shape changes. |
| F-49-04 | Add Central-local NO ACTION auth.Users FKs for Central CRM/Loyalty actor fields. Branch customer/employee identifiers remain typed projections/correlations, not Central user FKs. | No new column expected; enumerate fields. |
| F-50-01 | Add a unique alternate key on ExpenseApprovals(ExpenseApprovalId, ExpenseRequestId) and composite FK from ExpenseExecutions(ApprovedExpenseApprovalId, ExpenseRequestId). This proves the approval belongs to the executed request. | Existing columns expected; unique key and composite FK only. |
| F-50-02 | Prove MaintenanceAssignments asset and request belong to the same Branch, and MaintenanceWorkLogs assignment belongs to the same MaintenanceRequest. Prefer composite keys through BranchId and MaintenanceRequestId. | Add BranchId to assignment only if the existing row cannot prove the tuple; explicit approval required. |
| F-50-03 | Keep CashierShiftId and CashDrawerReconciliationId as Branch source correlations (no cross-database FK). Add SourceBranchId to each Central CashDepositLine and composite FK (CashDepositId, SourceBranchId) to CashDeposits so a line cannot be attached to another Branch's deposit. | SourceBranchId helper column requires approval; unique source keys are specified separately under F-50-05. |
| F-50-04 | Add Central-local auth.Users FKs for Central Operations/Maintenance/Alerts/Audit/Reporting actors only where the field is guaranteed to identify a Central user. Keep generic AuditEntries.ActorId polymorphic and Branch employee evidence as correlation. | Per-field actor matrix; no universal ActorId FK. |
| F-50-05 | Add unique source keys preventing a Branch shift/reconciliation from appearing in more than one active/closed deposit, plus idempotency uniqueness for repeated line ingestion. Name row-local amount checks and enforce deposit header/line totals transactionally. | Unique indexes and CHECKs; SourceBranchId helper depends on F-50-03 approval. |

## 3. Cross-workstream dependencies

- F-46-05 must align with TD-44 InventoryBatch Product/ProductUnit alternate-key decisions; do not define competing batch keys in Sales and Inventory.
- F-46-06 owns only the SalePaymentAllocations.PaymentTransactionId tender FK; F-47-01 owns the shared PaymentMethods projection/FK policy referenced by POS and Payments.
- F-47-02 and F-45-03 share a typed polymorphic-source policy; use the same closed mapping and no-cross-database rule.
- F-49-02 is a schema-shape change and must be approved before editing LoyaltyPointLotAllocations or its physical specification.
- F-50-03 and F-50-05 share CashDepositLines source identity; approve SourceBranchId once, then use it for the parent composite FK and unique source indexes.
- F-47-04 (split-tender refund representation) is a separate lifecycle/schema decision. It must be resolved before Refunds/RefundLines physical approval, but it is not a substitute for PaymentMethod/source FKs.

## 4. Approval boundary

This proposal is retained as a decision register. F-46-05's three helper columns and composite-key policy were explicitly approved by the owner on 2026-12-05 and incorporated into TD-20, TD-32G, TD-32L and TD-14. Other listed shape changes (including LoyaltyAccountId, CashDepositLines.SourceBranchId, actor-kind columns and a refund-allocation table) remain unapproved and must not be implemented without separate approval. EF Core entities and migrations remain blocked until the full TD-52 schema closure gate passes.

## 5. Recommended implementation order after approval

1. Resolve shared inventory/ProductUnit alternate keys and Branch projection FK policy (F-44-01/F-44-02/F-45-01).
2. Resolve POS/Returns batch lineage and tender/method references (F-46-05/F-46-06/F-47-01).
3. Resolve Payment/Refund typed source, actor and reconciliation references (F-47-02/F-47-03/F-47-05).
4. Resolve Online/Fulfillment composite tuples and inventory references (F-48-01/F-48-02).
5. Resolve Loyalty account ownership and customer/order tuples (F-49-01/F-49-02/F-49-03/F-49-04).
6. Resolve expense/maintenance/cash-deposit parent tuples and Central actors (F-50-01 through F-50-05).
7. Reconcile Identity, Catalog, Procurement and Pricing actor/relationship rows (F-41 through F-45).
8. Run SQL Server 2025 positive/negative FK, unique-key, delete-behavior and concurrency tests; then update TD-52 finding states only with evidence or explicit owner exception.

EF Core remains blocked until the full TD-52 gate passes.
