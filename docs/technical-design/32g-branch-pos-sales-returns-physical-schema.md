# TD-32G — Branch POS, Sales, Invoices, Returns and Shifts Physical Schema Decisions

**Version:** 0.3  
**Status:** Approved for physical mapping; owner-approved return-document treatment recorded 2026-12-01.  
**Date:** 2026-11-28  
**Depends on:** TD-20, TD-21, TD-26, TD-30, TD-31 and TD-32.

## 1. POS ownership

- Each Branch is authoritative for its own POS invoices, invoice lines/discounts, batch issues, cashier shifts, cash drawer, returns, inspections, dispositions and exchange links.
- Central receives immutable synchronized history/projections for reporting, audit and reconciliation. Central does not edit Branch invoice/stock facts.
- Completed financial and stock records are never deleted or rewritten; corrections use cancellation, refund, reversal or compensating movements.

## 2. Invoice numbering and completion

1. Invoice format is `{BranchCode}-{SequenceYear}-{SequenceNumber:D6}`, e.g. `BR01-2026-000001`.
2. `SequenceYear` is derived from the Branch-local business date using the Central-approved Branch time zone.
3. `InvoiceSequences` is a Branch-local counter scoped by Branch + SequenceYear. It is not a PK.
4. Allocate the next number atomically in the same Branch transaction that commits the completed sale. Failed payment attempts before sale completion do not consume an invoice number.
5. A committed invoice number is never reused. Gaps are allowed, including when an issued invoice is later cancelled.
6. Enforce unique (BranchId, SequenceYear, SequenceNumber) and unique formatted InvoiceNumber.
7. Final invoice payable amount is rounded once at the approved boundary to two decimals using TD-31 AwayFromZero. Intermediate unit, quantity, discount and allocation calculations retain decimal(18,3) precision; no component rounding is performed unless a future statutory requirement is approved.

## 3. Atomic POS sale transaction

The following must commit in one Branch database transaction:
- invoice header and line snapshots, including `ProductNameAr`/`ProductNameEn`, `UnitNameAr`/`UnitNameEn` and `UnitCode` snapshots;
- `SalesInvoiceLineAttributeSnapshots` for every actual product attribute value captured at sale completion;
- promotion/coupon discount snapshots;
- exact FEFO/FIFO inventory batch issues and InventoryMovement header/lines;
- confirmed tender/payment transaction and SalePaymentAllocations;
- cash drawer transaction for the cash portion only;
- durable Outbox message and ProcessedOperations/idempotency result.

A sale is completed only after confirmed tender allocations cover the final payable amount. A failed/declined terminal attempt does not complete the invoice or issue stock.

### Independent bank terminal
- The POS bank terminal remains independent and is not integrated through an SDK/API/webhook.
- Cashier manually records the terminal outcome and optional bank reference/receipt evidence.
- Store who recorded the outcome, time, POS device, shift, amount, method and reference; do not claim automated provider verification.
- A terminal result is accepted only through the authorized cashier workflow. Duplicate submission is idempotent.

## 4. Cashier shifts and cash drawer

- Enforce one active shift per Cashier per Branch, regardless of how many POS devices exist. Use a filtered unique index on (CashierEmployeeId) WHERE ShiftStatus=1, exactly as in TD-20: BranchId is implicit in the branch database (TD-01/TD-04 one-database-per-branch topology) and POSDeviceId is intentionally excluded from the unique key. The supporting indexes are CashierEmployeeId + ShiftStatus + OpenedAtUtc and POSDeviceId + ShiftStatus.
- A shift has one assigned POS device at opening; device/cashier/branch context is snapshotted on every drawer transaction.
- Cash drawer transactions are append-only financial events. Opening float, cash sale, cash refund, cash-in/out and approved deposit/adjustment are separate typed events.
- Sale/refund and corresponding drawer transaction are committed atomically.
- Shift close stores expected cash, counted cash, difference and required `DifferenceReason` whenever the difference is non-zero. Reconciliation does not rewrite prior drawer events.
- Do not allow editing/deleting a posted drawer transaction; use a compensating cash-in/out entry with actor, reason and audit.

## 5. Invoice snapshots and print/reprint

- Invoice header/lines retain product name/SKU, bilingual product names (`ProductNameAr`, `ProductNameEn`), bilingual unit names (`UnitNameAr`, `UnitNameEn`), `UnitCode`, quantity, base unit price, discounts, promotion/coupon IDs and versions, final amounts, currency and rounding result as immutable snapshots.
- `SalesInvoiceLineAttributeSnapshots` retains only product attributes with actual values at sale completion: AttributeCode, bilingual attribute names, ValueType and the matching typed value group (bilingual text pair or one language-neutral Number/Boolean/Date value). It has no FK to the current catalogue definition and is immutable with the completed invoice.
- Batch issue records retain exact batch IDs and actual batch costs for COGS. Composite product sales retain each component issue and cost.
- Reprint uses the retained invoice snapshot/document version. It never creates another invoice, sequence number, payment or stock movement.
- `InvoicePrintRecords` is an operational audit record for print/reprint actor, device, time, document version and result. The rendered invoice artifact is retained as a versioned object in managed object storage with SHA-256 content hash and metadata linking InvoiceId, document version, locale/template version, print record and creation time. Retention follows the legally validated retention matrix; no fixed duration is invented here.

## 6. Returns, inspection and exchanges

1. Every ordinary return references the original invoice and original invoice line. Exceptional no-invoice return requires Central decision before completion.
2. Returned quantity retains original invoice-line and batch-issue lineage, even if the original batch is depleted, transferred or closed.
3. A return line may map to multiple original batch issue rows. `SalesReturnBatchAllocations` records the exact original batch quantity/cost for each portion.
4. Inspection is recorded per line and quantity. One returned line may be split across multiple outcomes: sellable, quarantine/review, or damaged/expired.
5. Only inspected quantities approved as sellable may be posted back to available stock. Quarantined/damaged/expired quantities remain unavailable and follow the Central disposal process where required.
6. Return-to-stock or quarantine disposition and the corresponding Branch inventory movement commit atomically.
7. Refund is cash-only regardless of original tender. If any original successful tender was electronic, the cash refund requires prior Central approval and a recorded reason. Refund allocations remain linked proportionally to the original successful tenders under TD-31; no provider refund is executed.
8. Refund amount cannot exceed original paid amount or the remaining refundable amount of each original tender. The refund control row and cash drawer posting are concurrency-controlled in one transaction.
9. An exchange is a linked completed return plus a separate replacement sale; the two invoices/payment/stock effects are never merged.

### 6.1 Return document treatment (owner-approved 2026-12-01)

- Use the existing Branch-authoritative `sales.SalesReturns` and `sales.SalesReturnLines` records as the return document and its lines.
- Do not create a separate return invoice, do not create a new `SalesInvoices` row for a return, and do not allocate an invoice sequence number for it.
- The original completed sales invoice and its lines remain immutable. The return references the original invoice and original invoice line; no original invoice amount, quantity, discount, payment allocation, number or snapshot is rewritten.
- `ReturnReference` is the return's own identifier and is not an invoice number.
- Refund execution remains separate from return registration and is linked to the return. The refund may be pending or partial; its cash payout and cash-drawer transaction follow the approved TD-20/TD-32H rules.
- Keep returned/eligible value, actual refunded amount and stock-restoration quantity/value as separate measures. A return record alone does not prove a refund was paid or stock was restored.
- Sales reporting calculates net sales using completed invoices and their related returns. It must never update historical invoice totals to represent a return.
- **Owner-approved batch restoration policy (2026-12-01):** Never reopen or increase a depleted, transferred or closed original batch. For an inspected quantity approved as sellable, create a new Branch inventory batch at the accepted destination location, with its own Guid and immutable original quantity/cost snapshot. Preserve provenance to the original sale and every contributing original batch issue through `SalesReturnBatchAllocations` and the return/movement source references. The new batch uses the actual historical batch cost allocated to the returned quantity; do not infer FIFO/FEFO or substitute current product cost. Quarantined/damaged/expired quantities do not enter sellable stock. Creation of the new batch, return disposition and corresponding inventory movement/balance update are one Branch transaction. This closes the physical batch-restoration policy gate; SQL Server concurrency/lineage tests remain required.

This decision resolves the return-document/invoice and batch-restoration design questions. It does not authorize DDL or migrations. Versioned rendered invoice artifacts with SHA-256 metadata are the approved print-artifact direction; the retention duration remains subject to the legally validated retention matrix.

### 6.2 Physical inspection and disposition mapping

The logical TD-20 inspection/disposition tables are refined as follows so the approved per-quantity inspection rule is enforceable:

**Branch table `sales.SalesReturnInspections`**
- `SalesReturnInspectionId` — Guid v4 PK.
- `SalesReturnLineId` — required local FK to `SalesReturnLines`.
- `InspectedQuantity` — `decimal(18,3)`, required and greater than zero.
- `InspectionOutcome` — stable codes: `1 = Sellable`, `2 = QuarantineOrReview`, `3 = DamagedOrExpired`.
- `InspectionNotes` — nullable, max 1000.
- `InspectedByEmployeeId` — required local employee reference.
- `InspectedAtUtc` — required UTC instant.
- A unique alternate key on `(SalesReturnInspectionId, SalesReturnLineId)` supports the disposition consistency FK.
- Each row records one inspected quantity portion and exactly one outcome. Multiple rows for one return line represent mixed outcomes. The sum of inspected quantities across a line cannot exceed its returned quantity.

**Branch table `sales.SalesReturnDispositions`**
- Retain `SalesReturnDispositionId`, `SalesReturnLineId`, `DispositionType`, `Quantity`, `InventoryMovementId`, `InventoryQuarantineId`, `InventoryDisposalRequestId`, `DecidedByEmployeeId` and `DispositionAtUtc` as defined in TD-20.
- Add required `SalesReturnInspectionId` and a composite local FK `(SalesReturnInspectionId, SalesReturnLineId)` to the matching inspection row. This prevents a disposition from consuming another return line's inspection.
- Each disposition applies to one inspection row. Its cumulative disposition quantity cannot exceed that inspection's InspectedQuantity; enforce this in the Branch transaction with concurrency control, not a row-local CHECK.
- Application validation permits `ReturnToSellableStock` only for `Sellable` inspection; `Quarantine` only for `QuarantineOrReview` or `DamagedOrExpired`; and `AwaitCentralDisposalApproval` only for `DamagedOrExpired`.
- The stock/quarantine/disposal effect and its disposition record commit atomically. An inspection alone never changes available stock.

The above mapping makes the approved mixed-outcome behavior measurable and auditable. The owner-approved return-document treatment and batch-restoration policy are recorded in §6.1. The policy is resolved: a sellable returned quantity is restored through a new Branch batch with historical cost and original issue provenance. SQL Server concurrency and lineage tests remain required; do not reopen the original batch.

## 7. Paid invoice cancellation

- A paid invoice is never deleted or directly changed to erase its financial effect.
- Cancellation requires the approved cancellation workflow and Central decision where the policy requires it.
- The Branch applies the authorized cancellation command idempotently and creates compensating refund/stock movement records as applicable.
- The original invoice, payments, batch issue, cancellation request/decision and compensating records remain traceable.
- A duplicate cancellation command returns the original result and cannot reverse stock or cash twice.


### 7.1 Offline Central authorization and cancellation recovery

This workflow applies only to cancellation cases whose approved policy requires a Central decision. It does not make ordinary Branch-local POS operations dependent on Central availability.

**Separate request state from invoice state**
- The Branch creates a durable `InvoiceCancellationRequest` with a stable `CancellationRequestId`, `OperationId`, invoice reference, reason, requester and UTC creation time.
- The request state is `PendingCentralAuthorization`; the paid invoice remains paid and unchanged while the request is pending.
- Creating the request and its outbound message is one Branch database transaction. The Outbox message is retried until acknowledged; a local queue entry is not an approval.
- The persisted `RequestStatus` code mapping is `Submitted=1` (pending Central authorization), `Approved=2`, `Rejected=3`, `Expired=4` and `Applied=5`; enforce `CK_InvoiceCancellationRequests_RequestStatus_Code` with `RequestStatus IN (1,2,3,4,5)` on the Branch request and Central review copy. The request may progress through these states. `Applied=5` is recorded only after the Branch has successfully applied an approved decision and all required local compensations. The invoice lifecycle changes to Cancelled only after that local application.

**Central decision**
- Central receives the request idempotently, validates the invoice/request identity, the policy, the requester authority and the supplied reason, then durably records exactly one final decision for that request. Enforce a UNIQUE constraint/index on `InvoiceCancellationDecisions.InvoiceCancellationRequestId`; reconsideration after rejection requires a new request, not a second decision row.
- The decision message carries the original `CancellationRequestId` and `OperationId`, a unique `CentralCommandId`, decision, decision time and the required authorization/audit context.
- Central sends the durable decision through its Outbox. Branch stores the received decision in its Inbox before attempting local application.
- A Central approval authorizes Branch to attempt the operation; it does not itself cancel the invoice, refund cash or reverse stock.

**Branch application and atomicity**
- Before applying the decision, Branch verifies the command authenticity, correlation IDs, request/invoice identity, decision validity and current invoice state. A stale decision is not blindly applied; if the invoice or request has changed, Branch records a conflict/rejection outcome and routes it for reconciliation.
- For an approved, still-valid request, Branch applies the cancellation in one local SQL transaction: mark the request as applied and invoice as cancelled; create required compensating inventory movements; execute the cash refund and matching cash-drawer event when the approved cancellation includes a refund; record the `ProcessedOperations` result; and enqueue the outbound acknowledgement in the Outbox. All local effects commit or roll back together.
- The cash refund remains subject to TD-32H: refunds are paid from the Branch cash drawer; if any original successful tender was electronic, the required prior Central approval and reason must be present. No provider refund API is called.
- A rejected decision changes only the cancellation-request outcome; the paid invoice, stock and drawer remain unchanged. A failed local transaction leaves the approved request available for safe retry and does not partially cancel the invoice.

**Retry, duplicate delivery and recovery**
- Outbox delivery is at-least-once. Inbox receipt and `ProcessedOperations` enforce idempotency using the stable operation identity; duplicate requests or decisions return the previously recorded outcome and never repeat stock or cash effects.
- If Branch commits the cancellation but its acknowledgement is lost, Central retries the same command; Branch returns the stored result without applying the compensations again.
- If Branch is offline, only the Central-dependent cancellation remains pending. Normal authorized local sales and other independent operations continue.
- On reconnect/restart, workers resume pending Outbox/Inbox work from durable records. No distributed transaction spans Branch and Central databases; each side commits its own local state and communicates through durable messages.
- A decision arriving after expiry, after a conflicting invoice transition, or for a mismatched request/operation is not applied automatically; it is rejected or sent to an explicit reconciliation path.

**Required verification**
- Disconnect before request delivery, after Central approval, after Branch application but before acknowledgement, and during retry/restart.
- Replay duplicate requests and decisions; verify exactly one invoice cancellation, stock compensation, refund and drawer event.
- Deliver a late or mismatched decision and verify no stale command is applied.
- Force any local compensation step to fail and verify the entire Branch transaction rolls back while the durable approved command remains retryable.
- Verify ordinary Branch-local POS sales continue while Central is unreachable.

## 8. Physical constraints and indexes

- Unique Branch/year/sequence and formatted invoice number.
- Filtered unique active shift per Branch/Cashier.
- Append-only CashDrawerTransactions and posted InventoryMovements.
- Unique source OperationId/purpose keys for sale completion, return posting, refund posting and cancellation compensation.
- `SalesInvoiceLines` has a local FK to `SalesInvoices`, a unique `(SalesInvoiceId, LineNumber)` key, `LineNumber > 0`, and a composite FK `(ProductId, ProductUnitId)` to the Branch-local `catalog.ProductUnits(ProductId, ProductUnitId)` alternate key. The catalogue projection must expose that alternate unique key. All FKs use Restrict/No Action.
- `SalesInvoiceLines` CHECK constraints enforce `Quantity > 0`, `BaseQuantity > 0`, `ConversionFactorSnapshot > 0`, non-negative unit/gross/discount/net amounts, `DiscountAmount <= GrossLineAmount`, and `NetLineAmount = GrossLineAmount - DiscountAmount`.
- `WeightSource` is nullable with stable codes `1 = Scale`, `2 = Manual`; a named CHECK rejects all other values. A second CHECK requires `ManualWeightEnteredByEmployeeId` exactly for Manual and requires it to be NULL for NULL/Scale. Application validation enforces weighed-product compatibility and employee eligibility.
- `SalesInvoiceLineAttributeSnapshots` has a local FK to `SalesInvoiceLines`, a unique `(SalesInvoiceLineId, AttributeCode)` key, `DisplayOrder >= 0`, and a typed-value CHECK that enforces both the one-group-only rule and exact `ValueType` mapping (`1 = Text`, `2 = Number`, `3 = Boolean`, `4 = Date`). The bilingual text pair is one logical group; partial pairs, mismatched groups and unknown type codes are rejected.
- Positive invoice/return quantities, non-negative amounts and discount caps; stable status/type codes with named CHECK constraints.
- RowVersion on mutable shift, invoice workflow, return workflow and refund-control rows; immutable ledger/event rows do not require update-oriented rowversion.
- Local FKs only. Central approval IDs, online order IDs and external bank references are GUID/string correlations, not cross-database FKs.
- Central maintains read-only synchronized history projections for all TD-20 rows marked as Central history: `sales.CashierShifts`, `sales.CashDrawerTransactions`, `sales.CashDrawerReconciliations`, `sales.SalesInvoices`, `sales.SalesInvoiceLines`, `sales.SalesInvoiceDiscounts`, `sales.SalesInvoiceDiscountLineAllocations`, `sales.SalesInvoiceLineAttributeSnapshots`, `sales.SalesInvoiceBatchIssues`, `sales.CompositeSaleComponentIssues`, `sales.SalePaymentAllocations`, `sales.SalesReturns`, `sales.SalesReturnLines`, `sales.SalesReturnBatchAllocations`, `sales.SalesReturnInspections`, `sales.SalesReturnDispositions` and `sales.ExchangeLinks`.
- Central also keeps a review copy of Branch-originated `sales.InvoiceCancellationRequests`. `sales.InvoiceCancellationDecisions` and `sales.SalesReturnExceptionDecisions` are Central-authoritative decision tables, not synchronized Branch facts.
- `sales.SuspendedSales`, `sales.SuspendedSaleLines`, `sales.InvoiceSequences` and `sales.InvoicePrintRecords` remain Branch-only as specified by TD-20.
- Every synchronized row stores `SourceBranchId` and `SourceRecordId` (the original Branch record GUID), with a unique `(SourceBranchId, SourceRecordId)` key. Parent-child relationships use local FKs between Central projection rows where defined; source Branch identifiers are correlation data, never cross-database FKs. Central projections are immutable and cannot be edited as a second authority. The exact per-table projection columns, alternate keys and local FK tuples remain subject to the final row-by-row Central/Branch package audit.
- Quantity conversion uses the sale-time `ConversionFactorSnapshot`; `BaseQuantity` is the persisted converted inventory quantity. The exact quantity rounding/rejection boundary must follow the approved unit-precision contract and must not reuse JOD monetary rounding. Do not infer or introduce an independent SQL rounding rule in this POS schema.

## 9. Required tests

- Two devices attempting to open a shift for the same cashier.
- Concurrent invoice number allocation around year boundary and Branch time zone changes.
- Failed terminal attempt, retry and duplicate cashier confirmation.
- Atomic rollback across invoice, batch issue, payment allocation, drawer and Outbox.
- Return registration creates no new SalesInvoice and does not consume an invoice sequence; the original invoice and lines remain unchanged.
- Return record, partial/pending refund, refund cash-drawer posting and stock-restoration quantities/values remain independently reconcilable.
- Return line split across original batch issues where one batch is depleted.
- Mixed sellable/quarantine/damaged inspection quantities.
- Concurrent refunds against the same invoice and original tender cap.
- Paid cancellation replay and compensation idempotency.
- Reprint does not create new financial or inventory effects.
- Completed invoice lines preserve bilingual product/unit names and only populated product attributes as immutable snapshots, unaffected by later catalogue rename, deactivation or value changes.
- SQL Server rejects duplicate/non-positive line numbers, a ProductUnit belonging to another Product, invalid quantity/amount/discount relationships, invalid WeightSource/actor combinations, negative attribute DisplayOrder, partial typed values and ValueType/value-group mismatches.
- Replaying a synchronized invoice/line/attribute-snapshot source record for the same Branch cannot create a second Central projection row.

## 10. Approval record

The owner delegated detailed design decisions on 2026-11-28. This Branch POS/Sales/Returns physical design is approved for mapping. SQL sequence allocation and refund/stock concurrency algorithms must be verified with SQL Server 2025 integration tests.


## 12. Refund execution physical mapping based on approved ownership direction (2026-11-29)

The Branch is the physical cash-payout authority. The refund aggregate ownership is channel-specific: POS Refunds originate and remain authoritative in Branch, while Online Refunds are approved and owned by Central. Central stores read-only synchronized copies of completed POS refunds; it does not initiate a second payout.

### 12.1 Branch table payments.RefundExecutions

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| RefundExecutionId | uniqueidentifier | No | PK; Guid v4 |
| RefundId | uniqueidentifier | No | Stable Central/Branch correlation GUID; no local FK and no cross-database FK |
| SourceType | tinyint | No | POSRefund=1 / OnlineOrderRefund=2 |
| SourceTransactionId | uniqueidentifier | No | Local POS return/invoice or Online order correlation GUID |
| RefundAmount | decimal(18,3) | No | Positive cash amount |
| CurrencyCode | char(3) | No | JOD in first release |
| CashDrawerTransactionId | uniqueidentifier | No | Local FK → sales.CashDrawerTransactions |
| ExecutedByEmployeeId | uniqueidentifier | No | Central Employee GUID correlation; no local FK because Branch has no org.Employees table |
| ExecutedAtUtc | datetime2(3) | No | UTC |
| OperationId | uniqueidentifier | No | Stable idempotency identity |
| CentralCommandId | uniqueidentifier | Yes | Required for OnlineOrderRefund and for POSRefund when any original successful tender was electronic and Central approval is required; NULL only for cash-only POS refunds |

**Constraints and transaction boundary**
- Unique RefundId: one cash execution per refund record. A further partial refund is a new RefundId and new execution.
- Unique OperationId; duplicate command/retry returns the original execution result.
- RefundAmount > 0. RefundId/SourceType/SourceTransactionId must match the validated refund aggregate and source transaction before payout.
- For OnlineOrderRefund, CentralCommandId is required and the command must be authenticated, approved, unexpired under the command contract and durably recorded before payout.
- For POSRefund, Branch owns the refund aggregate and execution. CentralCommandId is required when any original successful tender was electronic, because the cash payout requires prior Central approval; it is NULL only when all original successful tenders were cash. The Application Layer validates this against the immutable original tender allocations before payout.
- RefundExecution, CashDrawerTransaction, refund-control cap update, ProcessedOperations and Outbox effect commit in one Branch transaction. A successful execution row is immutable; reversal is a separate compensating cash-drawer/financial event.
- Central receives the same RefundId, SourceBranchId and OperationId as an idempotent execution acknowledgement. No cross-database FK is created.

This table records the actual cash handover. It is not a provider refund attempt and does not call a bank/payment-provider API.


Additional RefundExecutions constraints: unique CashDrawerTransactionId ensures one cash drawer event cannot pay two refunds. CHECK RefundAmount > 0. CHECK requires CentralCommandId IS NOT NULL for SourceType=OnlineOrderRefund. For SourceType=POSRefund, CentralCommandId may be NULL only when all original successful tenders were cash; if any was electronic, the Application Layer requires a valid Central approval command before payout. The referenced CashDrawerTransaction must be a cash-out/refund transaction with the same amount and currency.


## 13. Branch POS Domain-code constraints

The Branch-authoritative POS tables must enforce:

- `sales.CashierShifts.ShiftStatus`: `CK_CashierShifts_ShiftStatus_Code`, predicate `ShiftStatus IN (1,2,3)`.
- `sales.CashDrawerTransactions.TransactionType`: `CK_CashDrawerTransactions_TransactionType_Code`, predicate `TransactionType IN (1,2,3,4,5,6)`.
- `sales.SuspendedSales.SuspendedStatus`: `CK_SuspendedSales_SuspendedStatus_Code`, predicate `SuspendedStatus IN (1,2,3)`.
- `sales.SalesInvoices.InvoiceStatus`: `CK_SalesInvoices_InvoiceStatus_Code`, predicate `InvoiceStatus IN (1,2,3)`.
- `sales.SalesReturns.ReturnStatus`: `CK_SalesReturns_ReturnStatus_Code`, predicate `ReturnStatus IN (1,2,3,4,5,6)`.

These constraints mirror the explicit numeric values in the corresponding Branch.Domain enums. Apply the same constraint names and predicates to the Central synchronized-history copies of these tables wherever TD-20/TD-32G defines such a copy; Central must not accept a code value the Branch source contract would reject. The status CHECKs do not replace transition validation, immutable-history rules, filtered unique active-shift indexes or transaction boundaries.

## 14. POS snapshot and refund-source code CHECK constraints

Apply the following named code allowlists to the Branch-authoritative POS tables and, for immutable POS history, the corresponding Central synchronized copies where the table is projected.

| Physical field | Required named CHECK | Exact predicate |
|---|---|---|
| Branch and Central `sales.SalesInvoiceLineAttributeSnapshots.ValueType` | `CK_SalesInvoiceLineAttributeSnapshots_ValueType_Code` | `ValueType IN (1,2,3,4)` |
| Branch `sales.SalesInvoiceLines.WeightSource` | `CK_SalesInvoiceLines_WeightSource_Code` | `WeightSource IS NULL OR WeightSource IN (1,2)` |
| Branch `payments.RefundExecutions.SourceType` | `CK_RefundExecutions_SourceType_Code` | `SourceType IN (1,2)` |

Add the separate conditional constraint `CK_SalesInvoiceLines_ManualWeightActor_Consistency`: Manual (WeightSource=2) requires `ManualWeightEnteredByEmployeeId IS NOT NULL`; NULL or Scale (WeightSource IS NULL OR WeightSource=1) requires `ManualWeightEnteredByEmployeeId IS NULL`. This is not part of the WeightSource allowlist itself.

The ValueType allowlist is the same shared Text=1, Number=2, Boolean=3, Date=4 contract used by catalogue attributes. The snapshot typed-value CHECK additionally enforces exactly one matching logical value group. Refund SourceType remains Branch-owned and does not reuse PaymentTransactions.SourceType or Central payment transaction source codes.


## 15. Remaining POS and returns numeric code CHECK constraints

The following TD-20 code families must have separate named allowlists. Branch is the source authority for POS/return execution records; immutable synchronized Central copies enforce the same predicate where present.

| Owning database | Physical field | Code family | Required named CHECK | Exact predicate |
|---|---|---|---|---|
| Branch and Central history copy | `sales.SalesInvoiceDiscounts.DiscountSourceType` | DiscountSourceType | `CK_SalesInvoiceDiscounts_DiscountSourceType_Code` | `DiscountSourceType IN (1,2,3)` |
| Branch and Central financial history | `sales.SalePaymentAllocations.AllocationStatus` | SalePaymentAllocationStatus | `CK_SalePaymentAllocations_AllocationStatus_Code` | `AllocationStatus IN (1,2,3,4)` |
| Branch | `sales.InvoicePrintRecords.PrintType` | InvoicePrintType | `CK_InvoicePrintRecords_PrintType_Code` | `PrintType IN (1,2)` |
| Branch and Central review copy | `sales.InvoiceCancellationRequests.RequestStatus` | InvoiceCancellationRequestStatus | `CK_InvoiceCancellationRequests_RequestStatus_Code` | `RequestStatus IN (1,2,3,4,5)` |
| Central | `sales.InvoiceCancellationDecisions.Decision` | InvoiceCancellationDecision | `CK_InvoiceCancellationDecisions_Decision_Code` | `Decision IN (1,2)` |
| Branch and Central synchronized history | `sales.SalesReturnInspections.InspectionOutcome` | SalesReturnInspectionOutcome | `CK_SalesReturnInspections_InspectionOutcome_Code` | `InspectionOutcome IN (1,2,3)` |
| Branch and Central synchronized history | `sales.SalesReturnDispositions.DispositionType` | SalesReturnDispositionType | `CK_SalesReturnDispositions_DispositionType_Code` | `DispositionType IN (1,2,3)` |
| Central | `sales.SalesReturnExceptionDecisions.Decision` | SalesReturnExceptionDecision | `CK_SalesReturnExceptionDecisions_Decision_Code` | `Decision IN (1,2)` |

### 15.1 Semantic safeguards

1. DiscountSourceType identifies the origin of an applied invoice discount; it is not a promotion-definition scope or promotion reward type.
2. SalePaymentAllocationStatus is a Branch tender-allocation lifecycle, distinct from TD-21 PaymentTransactionStatus and PaymentAttemptStatus.
3. InvoicePrintType records Original versus Reprint. Reprinting never creates a new invoice, sequence, payment or inventory movement.
4. InvoiceCancellationRequestStatus is separate from InvoiceCancellationDecision; the decision does not mean Branch compensation has already been applied.
5. SalesReturnInspectionOutcome records the inspection finding; SalesReturnDispositionType records the approved operational destination. Both are separate from SalesReturnStatus.
6. SalesReturnExceptionDecision is Central-owned and does not authorize a substitute return or bypass the approved return inspection/disposition workflow.


## 16. Invoice cancellation request physical constraints

- `InvoiceCancellationRequests.RequestStatus` uses `Submitted=1` (pending Central authorization), `Approved=2`, `Rejected=3`, `Expired=4` and `Applied=5` on the Branch request and Central review copy.
- Enforce `CK_InvoiceCancellationRequests_RequestStatus_Code` with the exact predicate `RequestStatus IN (1,2,3,4,5)` on both copies.
- `InvoiceCancellationDecisions.InvoiceCancellationRequestId` has a UNIQUE constraint/index in Central, enforcing at most one final decision per request. A rejected request is not reconsidered by adding another decision; a new request preserves the prior audit history.
- `Applied=5` is written only in the Branch transaction that commits invoice cancellation and every required compensating effect. A Central approval alone leaves the invoice unchanged.

These constraints refine the approved TD-20 logical model. They do not authorize EF Core or DDL before final schema approval.


## 17. Basket-discount line-allocation snapshot physical mapping (owner-approved 2026-12-03)

The owner approved the logical basket-discount allocation policy and the following Branch physical representation. This table is part of the immutable completed-sale snapshot and is synchronized to Central as read-only financial history.

### 17.1 Branch table `sales.SalesInvoiceDiscountLineAllocations`

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| `SalesInvoiceDiscountLineAllocationId` | uniqueidentifier | No | PK; Guid v4 |
| `SalesInvoiceId` | uniqueidentifier | No | Owning invoice; participates in both composite local FKs |
| `SalesInvoiceDiscountId` | uniqueidentifier | No | Local FK to `sales.SalesInvoiceDiscounts` |
| `SalesInvoiceLineId` | uniqueidentifier | No | Local FK to `sales.SalesInvoiceLines` |
| `AllocationBasisAmount` | decimal(18,3) | No | Eligible line net amount immediately before this specific basket discount; must be positive |
| `AllocatedAmount` | decimal(18,3) | No | Non-negative share of this specific basket discount |

### 17.2 Keys, constraints and allocation rules

- Enforce UNIQUE `(SalesInvoiceDiscountId, SalesInvoiceLineId)`; each invoice discount can allocate at most one row to a given invoice line.
- Add invoice-scoped alternate keys on `sales.SalesInvoiceDiscounts(SalesInvoiceDiscountId, SalesInvoiceId)` and `sales.SalesInvoiceLines(SalesInvoiceLineId, SalesInvoiceId)`.
- Enforce composite local FKs `(SalesInvoiceDiscountId, SalesInvoiceId)` → `sales.SalesInvoiceDiscounts(SalesInvoiceDiscountId, SalesInvoiceId)` and `(SalesInvoiceLineId, SalesInvoiceId)` → `sales.SalesInvoiceLines(SalesInvoiceLineId, SalesInvoiceId)`. This makes the invoice ownership explicit on each allocation row and prevents a discount from one invoice being paired with a line from another.
- `AllocationBasisAmount > 0`; `AllocatedAmount >= 0`. A zero allocation is valid when the exact proportional share is below the persisted precision unit.
- Only lines eligible for that particular basket discount receive allocation rows. The basis is the line gross amount less line-level discounts and any earlier discounts in the approved promotion order, immediately before this basket discount is applied.
- Each basket discount retains its own source identity and eligibility scope. Multiple basket discounts may allocate to the same line only when the approved stacking/coupon rules permit it.
- For each basket discount, the sum of its allocation rows must equal its source discount amount exactly. Enforce this aggregate invariant in the sale-completion transaction/application validation; it cannot be guaranteed by a row-local CHECK.
- Use deterministic largest-remainder apportionment in units of 0.001 JOD: calculate proportional shares at full available precision, assign whole 0.001 units below each exact share, then distribute remaining units by descending fractional remainder. Ties resolve by ascending invoice LineNumber, then SalesInvoiceLineId. Do not round intermediate calculations or independently round each component.
- The allocation rows are inserted in the same Branch transaction as the completed invoice, invoice discounts, payment allocations, inventory issues and Outbox record. They are immutable after sale completion.
- Return calculations use the saved allocation rows associated with the original invoice line and discount; they never recompute historical basket-discount shares from current promotions, prices or catalogue state.
- Central stores an immutable synchronized projection with the same source Branch identity and idempotency rules as other POS invoice history. Central does not recalculate or edit allocations.

### 17.3 Required verification

- Eligible and ineligible lines receive only the correct allocation rows for each discount.
- Multiple basket discounts preserve their independent source identity and obey stacking eligibility.
- Sum of allocated amounts equals each source basket discount exactly, including tie cases and residual distribution.
- Zero-share rows are handled consistently when a line is eligible but its exact share is below 0.001.
- Duplicate sale completion/replay cannot duplicate allocation rows.
- Allocation rows cannot reference a discount and line belonging to different invoices.
- Return calculations use the stored original allocations after promotion definitions, prices and product data change.
- SQL Server integration tests verify the composite keys/FKs, unique key, non-negative amounts, transaction atomicity and concurrent/idempotent sale completion.

This approval authorizes the physical table mapping above for implementation planning. It does not authorize EF Core mappings, DDL or migrations until the separate schema activation gate is explicitly closed. The return-domain calculation must also be updated to consume these immutable allocations before basket-discount returns are considered complete.


## 18. POS / Sales / Returns FK delete-behavior audit — 2026-12-03

The following delete-action mapping reconciles the physical relationships explicitly defined by TD-20, TD-32G and the POS relationship rows in TD-14. Every enumerated same-database FK uses SQL Server `ON DELETE NO ACTION`; any future EF Core relationship configuration must explicitly use `DeleteBehavior.NoAction`. No enumerated POS FK uses cascade delete, set-null or set-default. Nullable relationships remain nullable; NO ACTION controls deletion only when a referenced row exists.

### 18.1 Branch-authoritative POS relationships

| Dependent table / FK | Referenced Branch table / key | Nullability / shape | Delete behavior |
|---|---|---|---|
| `sales.SalesInvoices.CashierShiftId` | `sales.CashierShifts.CashierShiftId` | Required, single-column | NO ACTION |
| `sales.CashDrawerTransactions.CashierShiftId` | `sales.CashierShifts.CashierShiftId` | Required, single-column | NO ACTION |
| `sales.CashDrawerReconciliations.CashierShiftId` | `sales.CashierShifts.CashierShiftId` | Required, unique FK | NO ACTION |
| `sales.SuspendedSales.CashierShiftId` | `sales.CashierShifts.CashierShiftId` | Required, single-column | NO ACTION |
| `sales.SuspendedSaleLines.SuspendedSaleId` | `sales.SuspendedSales.SuspendedSaleId` | Required, single-column | NO ACTION |
| `sales.SalesInvoiceLines.SalesInvoiceId` | `sales.SalesInvoices.SalesInvoiceId` | Required, single-column | NO ACTION |
| `sales.SalesInvoiceLines(ProductId, ProductUnitId)` | `catalog.ProductUnits(ProductId, ProductUnitId)` | Required composite FK to the approved alternate key | NO ACTION |
| `sales.SalesInvoiceLineAttributeSnapshots.SalesInvoiceLineId` | `sales.SalesInvoiceLines.SalesInvoiceLineId` | Required, single-column | NO ACTION |
| `sales.SalesInvoiceDiscounts.SalesInvoiceId` | `sales.SalesInvoices.SalesInvoiceId` | Required, single-column | NO ACTION |
| `sales.SalesInvoiceDiscounts.SalesInvoiceLineId` | `sales.SalesInvoiceLines.SalesInvoiceLineId` | Optional, single-column; NULL for basket-level discount | NO ACTION |
| `sales.SalesInvoiceBatchIssues(SalesInvoiceLineId, ProductId, ProductUnitId)` | `sales.SalesInvoiceLines(SalesInvoiceLineId, ProductId, ProductUnitId)` | Required composite FK; helper ProductId/ProductUnitId are copied from the immutable invoice line | NO ACTION |
| `sales.SalesInvoiceBatchIssues(InventoryBatchId, ProductId, ProductUnitId)` | `inventory.InventoryBatches(InventoryBatchId, ProductId, ProductUnitId)` | Required composite FK to `AK_InventoryBatches_Batch_Product_Unit` | NO ACTION |
| `sales.CompositeSaleComponentIssues.SalesInvoiceLineId` | `sales.SalesInvoiceLines.SalesInvoiceLineId` | Required, single-column | NO ACTION |
| `sales.CompositeSaleComponentIssues(InventoryBatchId, ComponentProductId, ComponentProductUnitId)` | `inventory.InventoryBatches(InventoryBatchId, ProductId, ProductUnitId)` | Required composite FK to `AK_InventoryBatches_Batch_Product_Unit` | NO ACTION |
| `sales.SalePaymentAllocations.SalesInvoiceId` | `sales.SalesInvoices.SalesInvoiceId` | Required, single-column | NO ACTION |
| `sales.SalePaymentAllocations.PaymentTransactionId` | `payments.PaymentTransactions.PaymentTransactionId` | Required, Branch-local POS transaction; includes cash and independent terminal tenders | NO ACTION |
| `sales.SalePaymentAllocations.PaymentMethodId` | `payments.PaymentMethods.PaymentMethodId` | Required, Branch-local approved read-only method projection | NO ACTION |
| `payments.PaymentTransactions.SourceTransactionId` | `sales.SalesInvoices.SalesInvoiceId` | Required Branch POS source invoice FK; SourceType is POSInvoice only | NO ACTION |
| `payments.RefundTenderAllocations.RefundId` | `payments.Refunds.RefundId` | Required, Branch-local refund aggregate FK | NO ACTION |
| `payments.RefundTenderAllocations.OriginalPaymentTransactionId` | `payments.PaymentTransactions.PaymentTransactionId` | Required, Branch-local original successful tender FK, including single-tender refunds | NO ACTION |
| `sales.InvoicePrintRecords.SalesInvoiceId` | `sales.SalesInvoices.SalesInvoiceId` | Required, single-column | NO ACTION |
| `sales.InvoiceCancellationRequests.SalesInvoiceId` | `sales.SalesInvoices.SalesInvoiceId` | Required, Branch-local request | NO ACTION |
| `sales.SalesReturns.OriginalSalesInvoiceId` | `sales.SalesInvoices.SalesInvoiceId` | Optional only for the approved no-invoice exception | NO ACTION |
| `sales.SalesReturnLines.SalesReturnId` | `sales.SalesReturns.SalesReturnId` | Required, single-column | NO ACTION |
| `sales.SalesReturnLines.OriginalSalesInvoiceLineId` | `sales.SalesInvoiceLines.SalesInvoiceLineId` | Optional only for the approved no-invoice exception | NO ACTION |
| `sales.SalesReturnBatchAllocations(SalesReturnLineId, OriginalSalesInvoiceLineId)` | `sales.SalesReturnLines(SalesReturnLineId, OriginalSalesInvoiceLineId)` | Required composite FK; OriginalSalesInvoiceLineId is non-null on allocations | NO ACTION |
| `sales.SalesReturnBatchAllocations(SalesInvoiceBatchIssueId, OriginalSalesInvoiceLineId)` | `sales.SalesInvoiceBatchIssues(SalesInvoiceBatchIssueId, SalesInvoiceLineId)` | Required composite FK; proves exact original invoice-line lineage | NO ACTION |
| `sales.SalesReturnInspections.SalesReturnLineId` | `sales.SalesReturnLines.SalesReturnLineId` | Required, single-column | NO ACTION |
| `sales.SalesReturnDispositions.SalesReturnLineId` | `sales.SalesReturnLines.SalesReturnLineId` | Required, single-column | NO ACTION |
| `sales.SalesReturnDispositions(SalesReturnInspectionId, SalesReturnLineId)` | `sales.SalesReturnInspections(SalesReturnInspectionId, SalesReturnLineId)` | Required composite FK to the matching inspection alternate key | NO ACTION |
| `sales.SalesReturnDispositions.InventoryMovementId` | `inventory.InventoryMovements.InventoryMovementId` | Optional Branch-local FK when a stock movement is posted | NO ACTION |
| `sales.SalesReturnDispositions.InventoryQuarantineId` | `inventory.InventoryQuarantines.InventoryQuarantineId` | Optional Branch-local FK when a quarantine is created | NO ACTION |
| `sales.SalesReturnDispositions.InventoryDisposalRequestId` | `inventory.InventoryDisposalRequests.InventoryDisposalRequestId` | Optional Branch-local FK to the Branch-origin request header | NO ACTION |
| `sales.ExchangeLinks.SalesReturnId` | `sales.SalesReturns.SalesReturnId` | Required, single-column | NO ACTION |
| `sales.ExchangeLinks.ReplacementSalesInvoiceId` | `sales.SalesInvoices.SalesInvoiceId` | Required, single-column | NO ACTION |
| `payments.RefundExecutions.CashDrawerTransactionId` | `sales.CashDrawerTransactions.CashDrawerTransactionId` | Required, unique local FK | NO ACTION |

### 18.2 Additional explicitly scoped relationships

- Branch `sales.SalesInvoiceLines` exposes alternate key `(SalesInvoiceLineId, ProductId, ProductUnitId)`; `sales.SalesInvoiceBatchIssues` exposes `(SalesInvoiceBatchIssueId, SalesInvoiceLineId)`; and `sales.SalesReturnLines` exposes `(SalesReturnLineId, OriginalSalesInvoiceLineId)`. Their dependent FKs are the required composite NO ACTION relationships listed in §18.1. These keys are required even when the optional original invoice-line value on an exceptional return is NULL; `SalesReturnBatchAllocations.OriginalSalesInvoiceLineId` itself is always NOT NULL.
- `sales.SalesInvoiceDiscountLineAllocations` has two invoice-scoped composite local FKs: `(SalesInvoiceDiscountId, SalesInvoiceId)` to `sales.SalesInvoiceDiscounts(SalesInvoiceDiscountId, SalesInvoiceId)`, and `(SalesInvoiceLineId, SalesInvoiceId)` to `sales.SalesInvoiceLines(SalesInvoiceLineId, SalesInvoiceId)`. Both use NO ACTION.
- In Central, `sales.InvoiceCancellationDecisions.InvoiceCancellationRequestId` references the Central-local review copy of `sales.InvoiceCancellationRequests` and remains UNIQUE; `sales.SalesReturnExceptionDecisions.SalesReturnId` references the Central-local synchronized return row. Both FKs use NO ACTION.
- Central POS history projection FKs are enumerated in §19. Every source parent reference uses `(SourceBranchId, <SourceParentSourceGuid>)` to the principal projection's unique `(SourceBranchId, SourceRecordId)` key, with NO ACTION. The invoice-scoped discount-allocation relationships use the additional same-invoice tuples defined there. Do not target Central-generated projection PKs with Branch source GUIDs, and do not create cross-database FKs.
- Branch actor fields `payments.PaymentTransactions.ConfirmedByEmployeeId`, `payments.Refunds.RequestedByEmployeeId`, `payments.RefundMethodExceptionRequests.RequestedByEmployeeId` and `payments.RefundExecutions.ExecutedByEmployeeId` are Central Employee GUID correlations, not Branch FKs. Each required actor must equal the authenticated `org.BranchEmployeeSessions.EmployeeId` and be active in the same current `org.BranchAccessSnapshotEmployees` snapshot; validate Branch scope, employee status, session validity and required permission in the same command transaction. Branch has no `org.Employees` master/projection table, and snapshot employee rows are scoped to a specific BranchAccessSnapshotId rather than exposing a standalone employee principal key. Central synchronized POS history may enforce its local `org.Employees.EmployeeId` FK; this does not turn the Branch correlation into a cross-database FK.
- `sales.SalePaymentAllocations.PaymentMethodId` has a Branch-local NO ACTION FK to the approved Branch `payments.PaymentMethods` projection. Its Central synchronized history copy has the corresponding Central-local NO ACTION FK to Central `payments.PaymentMethods`, using the unchanged stable `PaymentMethodId`; this is not a cross-database FK. Branch `sales.SalePaymentAllocations.PaymentTransactionId` has the required Branch-local NO ACTION FK to Branch `payments.PaymentTransactions`. Central synchronized POS `SalePaymentAllocations` now uses `(SourceBranchId, PaymentTransactionId)` → Central `PaymentTransactions(SourceBranchId, SourceRecordId)` as specified in TD-32H §17.2. Central `PaymentTransactions` exposes the Branch-scoped alternate key defined in TD-32H §17.1; never infer a source row from PaymentTransactionId alone. Branch `RefundTenderAllocations` also has required local Refunds and PaymentTransactions FKs; Central refund tender relationships are defined in TD-32H §17.3. Actor IDs not explicitly listed above and other GUID/string source references remain correlations unless an exact same-database target and key are explicitly defined. Central IDs, approval IDs, online-order IDs, external bank references and Branch-origin GUIDs remain correlations where the target is in another database.
- `sales.SalesReturnDispositions.InventoryDisposalRequestId` is the original Branch-generated `InventoryDisposalRequests.InventoryDisposalRequestId`, preserved unchanged in Central. Branch has a local NO ACTION FK to its own request header. In the Central synchronized POS history copy, `(SourceBranchId, InventoryDisposalRequestId)` has a Central-local NO ACTION composite FK to `inventory.InventoryDisposalRequests(SourceBranchId, SourceRecordId)`; the principal tuple is unique in TD-32L §3.4. This is a same-database Central projection FK, not a cross-database FK.
- `InventoryMovementId` and `InventoryQuarantineId` in the Central SalesReturnDispositions copy remain Branch source GUID correlations in this batch. Their Central projection FK tuples are intentionally deferred to F-46-02; do not point them directly at Central-generated inventory projection primary keys.

### 18.3 Retention and implementation boundary

POS invoices, invoice lines, payment allocations, drawer events, return records, inspections, dispositions, exchange links, cancellation decisions and refund execution evidence are retained as financial/operational history. Corrections use approved cancellation, refund, reversal or compensating events; they do not physically delete parent records. NO ACTION is the database safeguard and does not replace Application authorization, immutable-history rules, transaction boundaries or concurrency controls.

This closes the documentation-level delete-action mapping for the enumerated POS / Sales / Returns relationships only. It does not prove generated SQL, deployed constraints, EF Core mappings, Central projection parity or SQL Server concurrency behavior. The final Central/Branch package audit and explicit owner sign-off remain open. No EF Core mapping, DbContext, DDL or migration is authorized by this section.


## 19. Central POS history projection FK tuple matrix — 2026-12-05

This section closes the documentation-level Central projection tuple audit for the Branch-originated POS/Sales history rows. It uses the common projection identity already required by TD-20 §2 and TD-32G §8: every synchronized row stores `SourceBranchId` and its original Branch `SourceRecordId`, with a unique alternate key on `(SourceBranchId, SourceRecordId)`. The child relationship columns retain the original Branch-generated parent GUIDs; Central does not substitute its independently generated projection PKs into those source columns. For product/unit-sensitive POS rows, the additional Central-local alternate keys below include the immutable product/unit or original invoice-line tuple.

All FKs below are Central-local, composite and `ON DELETE NO ACTION`. Each dependent and principal are in the Central database. The first column in every tuple is `SourceBranchId`, so a child from one Branch cannot attach to a parent projection from another Branch. Each principal's `(SourceBranchId, SourceRecordId)` key is unique by the common projection contract. The Central POS dependent projections mirror the three approved Branch helper columns from TD-20; no additional Central-only helper column is introduced, and no cross-database FK is created.

| Central dependent projection | FK dependent tuple | Central principal projection | FK principal tuple | Nullability / notes |
|---|---|---|---|---|
| `sales.CashDrawerTransactions` | `(SourceBranchId, CashierShiftId)` | `sales.CashierShifts` | `(SourceBranchId, SourceRecordId)` | Required |
| `sales.CashDrawerReconciliations` | `(SourceBranchId, CashierShiftId)` | `sales.CashierShifts` | `(SourceBranchId, SourceRecordId)` | Required |
| `sales.SalesInvoices` | `(SourceBranchId, CashierShiftId)` | `sales.CashierShifts` | `(SourceBranchId, SourceRecordId)` | Required |
| `sales.SalesInvoiceLines` | `(SourceBranchId, SalesInvoiceId)` | `sales.SalesInvoices` | `(SourceBranchId, SourceRecordId)` | Required |
| `sales.SalesInvoiceLineAttributeSnapshots` | `(SourceBranchId, SalesInvoiceLineId)` | `sales.SalesInvoiceLines` | `(SourceBranchId, SourceRecordId)` | Required |
| `sales.SalesInvoiceDiscounts` | `(SourceBranchId, SalesInvoiceId)` | `sales.SalesInvoices` | `(SourceBranchId, SourceRecordId)` | Required |
| `sales.SalesInvoiceDiscounts` | `(SourceBranchId, SalesInvoiceLineId)` | `sales.SalesInvoiceLines` | `(SourceBranchId, SourceRecordId)` | Optional; NULL for basket-level discount |
| `sales.SalesInvoiceDiscountLineAllocations` | `(SourceBranchId, SalesInvoiceDiscountId, SalesInvoiceId)` | `sales.SalesInvoiceDiscounts` | `(SourceBranchId, SourceRecordId, SalesInvoiceId)` | Required; invoice-scoped alternate key on principal |
| `sales.SalesInvoiceDiscountLineAllocations` | `(SourceBranchId, SalesInvoiceLineId, SalesInvoiceId)` | `sales.SalesInvoiceLines` | `(SourceBranchId, SourceRecordId, SalesInvoiceId)` | Required; invoice-scoped alternate key on principal |
| `sales.SalesInvoiceBatchIssues` | `(SourceBranchId, SalesInvoiceLineId, ProductId, ProductUnitId)` | `sales.SalesInvoiceLines` | `(SourceBranchId, SourceRecordId, ProductId, ProductUnitId)` | Required; Central invoice-line projection exposes this alternate key |
| `sales.SalesInvoiceBatchIssues` | `(SourceBranchId, InventoryBatchId, ProductId, ProductUnitId)` | `inventory.InventoryBatches` | `(SourceBranchId, SourceRecordId, ProductId, ProductUnitId)` | Required; same Branch, exact batch, product and unit |
| `sales.CompositeSaleComponentIssues` | `(SourceBranchId, SalesInvoiceLineId)` | `sales.SalesInvoiceLines` | `(SourceBranchId, SourceRecordId)` | Required |
| `sales.CompositeSaleComponentIssues` | `(SourceBranchId, InventoryBatchId, ComponentProductId, ComponentProductUnitId)` | `inventory.InventoryBatches` | `(SourceBranchId, SourceRecordId, ProductId, ProductUnitId)` | Required; same Branch and exact component product/unit |
| `sales.SalesReturnBatchAllocations` | `(SourceBranchId, SalesReturnLineId, OriginalSalesInvoiceLineId)` | `sales.SalesReturnLines` | `(SourceBranchId, SourceRecordId, OriginalSalesInvoiceLineId)` | Required; no-invoice exception returns cannot have batch allocations |
| `sales.SalesReturnBatchAllocations` | `(SourceBranchId, SalesInvoiceBatchIssueId, OriginalSalesInvoiceLineId)` | `sales.SalesInvoiceBatchIssues` | `(SourceBranchId, SourceRecordId, SalesInvoiceLineId)` | Required; exact original invoice-line provenance |
| `sales.SalePaymentAllocations` | `(SourceBranchId, SalesInvoiceId)` | `sales.SalesInvoices` | `(SourceBranchId, SourceRecordId)` | Required |
| `sales.SalePaymentAllocations` | `(SourceBranchId, PaymentTransactionId)` | `payments.PaymentTransactions` | `(SourceBranchId, SourceRecordId)` | Required; Central POS history only |
| `sales.InvoiceCancellationRequests` | `(SourceBranchId, SalesInvoiceId)` | `sales.SalesInvoices` | `(SourceBranchId, SourceRecordId)` | Required |
| `sales.SalesReturns` | `(SourceBranchId, OriginalSalesInvoiceId)` | `sales.SalesInvoices` | `(SourceBranchId, SourceRecordId)` | Optional only for the approved no-invoice exception |
| `sales.SalesReturnLines` | `(SourceBranchId, SalesReturnId)` | `sales.SalesReturns` | `(SourceBranchId, SourceRecordId)` | Required |
| `sales.SalesReturnLines` | `(SourceBranchId, OriginalSalesInvoiceLineId)` | `sales.SalesInvoiceLines` | `(SourceBranchId, SourceRecordId)` | Optional only for the approved no-invoice exception |
| `sales.SalesReturnBatchAllocations` | `(SourceBranchId, SalesReturnLineId)` | `sales.SalesReturnLines` | `(SourceBranchId, SourceRecordId)` | Required |
| `sales.SalesReturnBatchAllocations` | `(SourceBranchId, SalesInvoiceBatchIssueId)` | `sales.SalesInvoiceBatchIssues` | `(SourceBranchId, SourceRecordId)` | Required; exact original-line equality remains F-46-05 |
| `sales.SalesReturnInspections` | `(SourceBranchId, SalesReturnLineId)` | `sales.SalesReturnLines` | `(SourceBranchId, SourceRecordId)` | Required |
| `sales.SalesReturnDispositions` | `(SourceBranchId, SalesReturnLineId)` | `sales.SalesReturnLines` | `(SourceBranchId, SourceRecordId)` | Required |
| `sales.SalesReturnDispositions` | `(SourceBranchId, InventoryMovementId)` | `inventory.InventoryMovements` | `(SourceBranchId, SourceRecordId)` | Optional when a movement is posted |
| `sales.SalesReturnDispositions` | `(SourceBranchId, InventoryQuarantineId)` | `inventory.InventoryQuarantines` | `(SourceBranchId, SourceRecordId)` | Optional when quarantined |
| `sales.SalesReturnDispositions` | `(SourceBranchId, InventoryDisposalRequestId)` | `inventory.InventoryDisposalRequests` | `(SourceBranchId, SourceRecordId)` | Optional; retains the F-46-01 resolved Branch request identity |
| `sales.ExchangeLinks` | `(SourceBranchId, SalesReturnId)` | `sales.SalesReturns` | `(SourceBranchId, SourceRecordId)` | Required |
| `sales.ExchangeLinks` | `(SourceBranchId, ReplacementSalesInvoiceId)` | `sales.SalesInvoices` | `(SourceBranchId, SourceRecordId)` | Required |

**Invoice-scoped and batch-provenance alternate keys:** Central `sales.SalesInvoiceDiscounts` and `sales.SalesInvoiceLines` expose unique alternate keys `(SourceBranchId, SourceRecordId, SalesInvoiceId)`. Central `sales.SalesInvoiceLines` additionally exposes `(SourceBranchId, SourceRecordId, ProductId, ProductUnitId)`; `sales.SalesInvoiceBatchIssues` exposes `(SourceBranchId, SourceRecordId, SalesInvoiceLineId)`; and `sales.SalesReturnLines` exposes `(SourceBranchId, SourceRecordId, OriginalSalesInvoiceLineId)`. Central `inventory.InventoryBatches` exposes `(SourceBranchId, SourceRecordId, ProductId, ProductUnitId)` as defined in TD-32L §3.1. These keys secure the six product/unit and original-line FKs above. These support the two three-column allocation FKs above and prove that the discount and line belong to the same original invoice and source Branch. The `SalesInvoiceId` values on those principal projections are the original Branch invoice GUID, not a Central-generated invoice PK.

**Identity and validation safeguards:**
1. Every projected child retains the original Branch parent GUID in the named relationship column; `SourceBranchId` is copied from the authenticated synchronization envelope, not trusted from an unvalidated payload.
2. The central projection principal's `SourceRecordId` is the exact source parent GUID. The unique source identity key prevents cross-Branch collisions and duplicate parent projections.
3. Optional FKs are NULL only for the documented no-invoice or not-yet-posted stock-effect cases. A non-NULL source GUID must resolve to the same Branch's Central projection.
4. This matrix establishes parent existence, source-Branch scope, exact batch product/unit equality and exact return-to-original-line lineage for F-46-05. The POS PaymentTransaction composite FK is specified separately in TD-32H §17.2 and tested with the payment/refund SQL Server 2025 batch; aggregate quantity/amount invariants remain separate.
5. Central invoice/return history is immutable. Corrections use approved compensating events; no parent is physically deleted. All FKs use NO ACTION.

**Evidence boundary:** TD-32L §§3.1–3.4 defines the Central inventory projection source keys; TD-20 §2 and TD-32G §8 define the same source identity contract for Central POS projections. PR #273 passed four dedicated SQL Server 2025 (17.x) contract-DDL tests covering F-46-05 Branch/Central batch and return-lineage tuples plus F-46-06 required Branch tender FK and NO ACTION behavior. Remaining Central projection FKs, duplicate source replay, other POS FKs, aggregate/transaction invariants and broader package checks still require their own SQL Server 2025 evidence. These tests do not prove production deployment; no EF Core mappings or migrations are authorized until whole-schema closure and approval.

## 20. Named POS and return row-local CHECK constraints — 2026-12-05

The following deterministic `CK_{Table}_{Rule}` constraints make the row-local predicates already required by TD-20 and this document explicit. They apply in the Branch authority and in a Central immutable synchronized-history copy only where that table is projected. Branch-only records such as `payments.RefundExecutions` are explicitly scoped to Branch. Names may be identical across independent databases; each database owns and enforces its own local constraint.

| Owning database | Physical table | Required named CHECK | Exact predicate |
|---|---|---|---|
| Branch and Central synchronized history | `sales.SalesInvoiceLines` | `CK_SalesInvoiceLines_Quantity_Positive` | `Quantity > 0` |
| Branch and Central synchronized history | `sales.SalesInvoiceLines` | `CK_SalesInvoiceLines_BaseQuantity_Positive` | `BaseQuantity > 0` |
| Branch and Central synchronized history | `sales.SalesInvoiceLines` | `CK_SalesInvoiceLines_ConversionFactorSnapshot_Positive` | `ConversionFactorSnapshot > 0` |
| Branch and Central synchronized history | `sales.SalesInvoiceLines` | `CK_SalesInvoiceLines_MonetaryAmounts_NonNegative` | `UnitPrice >= 0 AND GrossLineAmount >= 0 AND DiscountAmount >= 0 AND NetLineAmount >= 0` |
| Branch and Central synchronized history | `sales.SalesInvoiceLines` | `CK_SalesInvoiceLines_DiscountAmount_NotAboveGross` | `DiscountAmount <= GrossLineAmount` |
| Branch and Central synchronized history | `sales.SalesInvoiceLines` | `CK_SalesInvoiceLines_NetAmount_MatchesGrossLessDiscount` | `NetLineAmount = GrossLineAmount - DiscountAmount` |
| Branch and Central synchronized history | `sales.SalesInvoiceLineAttributeSnapshots` | `CK_SalesInvoiceLineAttributeSnapshots_DisplayOrder_NonNegative` | `DisplayOrder >= 0` |
| Branch and Central synchronized history | `sales.SalesInvoiceLineAttributeSnapshots` | `CK_SalesInvoiceLineAttributeSnapshots_ValueGroup_MatchesType` | `(ValueType = 1 AND TextValueAr IS NOT NULL AND TextValueEn IS NOT NULL AND NumberValue IS NULL AND BooleanValue IS NULL AND DateValue IS NULL) OR (ValueType = 2 AND TextValueAr IS NULL AND TextValueEn IS NULL AND NumberValue IS NOT NULL AND BooleanValue IS NULL AND DateValue IS NULL) OR (ValueType = 3 AND TextValueAr IS NULL AND TextValueEn IS NULL AND NumberValue IS NULL AND BooleanValue IS NOT NULL AND DateValue IS NULL) OR (ValueType = 4 AND TextValueAr IS NULL AND TextValueEn IS NULL AND NumberValue IS NULL AND BooleanValue IS NULL AND DateValue IS NOT NULL)` |
| Branch and Central synchronized history | `sales.SalesInvoiceDiscountLineAllocations` | `CK_SalesInvoiceDiscountLineAllocations_AllocationBasisAmount_Positive` | `AllocationBasisAmount > 0` |
| Branch and Central synchronized history | `sales.SalesInvoiceDiscountLineAllocations` | `CK_SalesInvoiceDiscountLineAllocations_AllocatedAmount_NonNegative` | `AllocatedAmount >= 0` |
| Branch and Central synchronized history | `sales.SalesReturnInspections` | `CK_SalesReturnInspections_InspectedQuantity_Positive` | `InspectedQuantity > 0` |
| Branch and Central synchronized history | `sales.SalesReturnDispositions` | `CK_SalesReturnDispositions_Quantity_Positive` | `Quantity > 0` |
| Branch | `payments.RefundExecutions` | `CK_RefundExecutions_RefundAmount_Positive` | `RefundAmount > 0` |
| Branch | `payments.RefundExecutions` | `CK_RefundExecutions_CentralCommandId_Representation` | `((SourceType = 2 AND CentralCommandId IS NOT NULL) OR SourceType = 1)` |

The value-group CHECK is intentionally independent from the existing `ValueType IN (1,2,3,4)` allowlist: it rejects unknown values as well as partial bilingual text pairs and populated values in more than one typed group. The separate `WeightSource` and manual-weight-actor checks remain as previously declared.

These are row-local checks only. Basket-discount allocation totals, cumulative inspected/disposition quantities, return/refund caps, and all concurrency-sensitive aggregate rules remain transaction/application invariants and must not be represented as per-row CHECK constraints. **SQL Server 2025 evidence:** all 12 named POS/Sales/Return row-local CHECKs for F-46-03 were verified on Branch and Central isolated contract copies in PR #305 (positive/negative cases, exact catalog names, enabled/trusted metadata and TD-36/TD-37 predicate parity). This does not prove production DDL deployment; the aggregate transaction/concurrency gates remain separate.
