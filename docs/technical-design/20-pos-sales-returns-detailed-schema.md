# TD-20 — Detailed Logical Schema: POS, Sales, Invoices, Returns and Exchanges

**Version:** 0.3  
**Status:** Approved by owner (2026-11-28; return-document treatment approved 2026-12-01)  
**Date:** 2026-11-07  
**Scope:** Cashier shifts and drawers, suspended carts, POS invoices and snapshots, invoice numbering/printing, cancellation approvals, returns/inspection/disposition and exchanges.  
**Depends on:** Approved BRS Units 06–07, POS-01–POS-20, PMT-01–PMT-16, RET-02–RET-07, P11–P20, GAP-01–GAP-08, TD-03, TD-04, TD-13 and TD-14.

> This document specifies Branch-owned POS/sales records and their Central synchronized history. Payment execution remains in Payments & Refunds; physical stock remains in Inventory & Stock. It is a design proposal, not executable DDL, EF Core code or a migration.

## 1. Shared conventions and invariants

1. Every PK is application-generated UUID v4 (`Guid` / SQL Server `uniqueidentifier`); no integer identity PK.
2. Quantities use `decimal(18,3)`; currency amounts use `decimal(18,3)` for internal JOD calculations. Final JOD invoice payable/display amounts are rounded once to two decimals using .NET `MidpointRounding.AwayFromZero`, as approved in TD-31. Intermediate unit-price, discount and calculation values retain `decimal(18,3)` precision and are not rounded for display.
3. All event timestamps use `datetime2(3)` UTC. `SequenceYear` is computed using the Branch's configured business time zone, not UTC year.
4. The Branch database that executed the sale is authoritative for the invoice, shift, drawer, return and local cash operation. Central receives immutable synchronized history/projections.
5. A completed invoice is an immutable financial/operational snapshot. Later changes to product, unit, price, promotion, customer or supplier master data do not rewrite it.
6. A sale cannot complete without an open cashier shift, sufficient sellable stock and fully confirmed payment allocations equal to the full invoice total.
7. Split tender is supported, but no unpaid/credit balance is created.
8. Payment state, invoice state, return inspection/disposition and refund state are separate. A return is not a refund; a refund is not a stock movement.
9. Reprinting reuses the same invoice and number. It creates only a print audit record.
10. Return stock is pending inspection and cannot become sellable until the approved disposition is recorded. Damaged/expired stock remains isolated pending Central disposal approval.
11. A replacement sale in an exchange is a separate invoice linked to the return; neither transaction overwrites the other.

## 2. Database placement

| Table | Central DB | Each Branch DB |
|---|---|---|
| CashierShifts, CashDrawerTransactions, CashDrawerReconciliations | Immutable synchronized history | Authoritative |
| SuspendedSales, SuspendedSaleLines | No | Authoritative local draft |
| SalesInvoices, SalesInvoiceLines, SalesInvoiceDiscounts, SalesInvoiceDiscountLineAllocations | Immutable synchronized history | Authoritative |
| SalesInvoiceBatchIssues, CompositeSaleComponentIssues | Immutable synchronized history | Authoritative |
| InvoiceSequences, InvoicePrintRecords | No | Authoritative |
| SalePaymentAllocations | Financial history projection | Authoritative POS allocation record |
| InvoiceCancellationRequests | Central review copy | Branch request origin |
| InvoiceCancellationDecisions | Authoritative | No |
| SalesReturns, SalesReturnLines, SalesReturnBatchAllocations, Inspections, Dispositions | Synchronized history/projection | Authoritative return execution |
| SalesReturnExceptionDecisions | Authoritative | No |
| ExchangeLinks | Synchronized history | Authoritative link |

Branch-originated cancellation/return requests and all synchronized POS history rows retain their original source GUID in `SourceRecordId`; each Central projection row also carries authenticated `SourceBranchId` and a unique `(SourceBranchId, SourceRecordId)` key. Central child rows retain the original Branch parent GUID in their relationship columns and use Central-local composite FKs scoped by SourceBranchId, never a cross-database FK or a Central-generated PK substituted into a source identifier. Basket-discount allocations additionally preserve the same-invoice tuple across both parent projections.

## 3. Cashier shifts and cash drawer

### 3.1 `sales.CashierShifts` — Branch authoritative

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CashierShiftId | uniqueidentifier | No | PK; UUID v4 |
| CashierEmployeeId | uniqueidentifier | No | Employee GUID; Branch authorization snapshot reference |
| POSDeviceId | uniqueidentifier | No | Registered POS device GUID |
| ShiftStatus | tinyint | No | Open=1 / Closing=2 / Closed=3; CHECK ShiftStatus IN (1,2,3) |
| OpenedAtUtc | datetime2(3) | No | UTC |
| OpeningCashAmount | decimal(18,3) | No | Counted opening float |
| ClosedAtUtc | datetime2(3) | Yes | UTC |
| ClosedByEmployeeId | uniqueidentifier | Yes | Employee GUID |
| CreatedOperationId | uniqueidentifier | No | Idempotent shift opening |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- At most one active shift per cashier per Branch, regardless of POS device, enforced within each Branch database by a filtered unique index on (CashierEmployeeId) WHERE ShiftStatus=1. BranchId is implicit in the database and POSDeviceId is intentionally excluded from the unique key.
- Index CashierEmployeeId + ShiftStatus + OpenedAtUtc and POSDeviceId + ShiftStatus.
- A POS sale requires a valid open shift associated with the active cashier and device.
- Branch database identity supplies BranchId; no Central Branch FK.

### 3.2 `sales.CashDrawerTransactions` — Branch authoritative

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CashDrawerTransactionId | uniqueidentifier | No | PK; UUID v4 |
| CashierShiftId | uniqueidentifier | No | FK → CashierShifts |
| TransactionType | tinyint | No | OpeningFloat=1 / CashSale=2 / CashRefund=3 / CashIn=4 / CashOut=5 / ApprovedAdjustment=6; CHECK TransactionType IN (1,2,3,4,5,6) |
| Amount | decimal(18,3) | No | Positive amount; direction determined by type |
| SourceTransactionType | nvarchar(80) | Yes | Invoice / Refund / Other |
| SourceTransactionId | uniqueidentifier | Yes | Source GUID |
| RecordedByEmployeeId | uniqueidentifier | No | Actor |
| RecordedAtUtc | datetime2(3) | No | UTC |
| Reason | nvarchar(500) | Yes | Required for manual cash-in/out/adjustment |
| OperationId | uniqueidentifier | No | Idempotency key |

**Constraints**
- FK to CashierShifts; no cascade delete.
- Cashier cannot create an unauthorized adjustment or edit/delete a posted drawer transaction.
- Cash sales/refunds link to their originating invoice/refund allocation.

### 3.3 `sales.CashDrawerReconciliations` — Branch authoritative

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CashDrawerReconciliationId | uniqueidentifier | No | PK; UUID v4 |
| CashierShiftId | uniqueidentifier | No | Unique FK → CashierShifts |
| ExpectedCashAmount | decimal(18,3) | No | Calculated from opening float and posted drawer transactions |
| CountedCashAmount | decimal(18,3) | No | Actual counted amount |
| DifferenceAmount | decimal(18,3) | No | Counted minus expected |
| DifferenceReason | nvarchar(1000) | Yes | Required when DifferenceAmount is non-zero; otherwise optional |
| ReconciledByEmployeeId | uniqueidentifier | No | Closing cashier/authorized actor |
| ReconciledAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- One reconciliation per shift; immutable after shift close.
- ExpectedCashAmount is system-calculated and cannot be edited by Cashier.
- Difference is retained for Central review; cashier cannot delete or alter it.

## 4. Suspended POS carts

### 4.1 `sales.SuspendedSales` and `SuspendedSaleLines` — Branch

**`SuspendedSales`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SuspendedSaleId | uniqueidentifier | No | PK; UUID v4 |
| CashierShiftId | uniqueidentifier | No | FK → CashierShifts |
| CashierEmployeeId | uniqueidentifier | No | Employee GUID |
| POSDeviceId | uniqueidentifier | No | Device GUID |
| SuspendedStatus | tinyint | No | Suspended=1 / Resumed=2 / Cancelled=3; CHECK SuspendedStatus IN (1,2,3) |
| CreatedAtUtc | datetime2(3) | No | UTC |
| SuspendedAtUtc | datetime2(3) | No | UTC |
| ResumedAtUtc | datetime2(3) | Yes | UTC |
| RowVersion | rowversion | No | Concurrency token |

**`SuspendedSaleLines`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SuspendedSaleLineId | uniqueidentifier | No | PK; UUID v4 |
| SuspendedSaleId | uniqueidentifier | No | FK → SuspendedSales |
| ProductId | uniqueidentifier | No | Product GUID |
| ProductUnitId | uniqueidentifier | No | Product unit GUID |
| Quantity | decimal(18,3) | No | Positive quantity |
| LastDisplayedUnitPrice | decimal(18,3) | Yes | Informational only; never authoritative on resume |
| AddedAtUtc | datetime2(3) | No | UTC |

**Constraints and indexes**
- SuspendedSale → Lines is 1:N.
- A suspended cart is not an invoice and does not deduct stock or allocate payment.
- On resume, all prices/promotions are recalculated using current approved data; changed values are shown and cashier confirmation is required before completion.
- The old displayed price cannot be used to bypass an expired price/promotion.

## 5. POS invoices and line snapshots

### 5.1 `sales.InvoiceSequences` — Branch

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| InvoiceSequenceId | uniqueidentifier | No | PK; UUID v4 |
| SequenceYear | int | No | Branch-local business year |
| LastIssuedNumber | bigint | No | Monotonic counter |
| UpdatedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Unique SequenceYear within the Branch DB.
- Sequence allocation is atomic and transaction-safe; concurrent cashiers cannot receive the same number.
- The counter is not a primary key. No integer identity is used.
- Invoice format is `BR01-YYYY-000001`; BranchCode + SequenceYear + SequenceNumber is unique.
- SequenceYear uses the configured Branch time zone. Allocate the next number atomically in the same Branch transaction that commits the completed sale. Failed payment attempts before sale completion do not consume an invoice number. Gaps are allowed when a committed invoice is later cancelled; a committed/allocated invoice number is never reused.

### 5.2 `sales.SalesInvoices` — Branch authoritative; Central immutable history

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SalesInvoiceId | uniqueidentifier | No | PK; UUID v4 |
| InvoiceNumber | nvarchar(40) | No | Human-readable branch/year/sequence number |
| SequenceYear | int | No | Branch-local year |
| SequenceNumber | bigint | No | Branch/year sequence |
| CashierShiftId | uniqueidentifier | No | FK → CashierShifts |
| CashierEmployeeId | uniqueidentifier | No | Employee GUID snapshot/reference |
| POSDeviceId | uniqueidentifier | No | Device GUID |
| CustomerId | uniqueidentifier | Yes | Customer GUID if customer identified |
| InvoiceStatus | tinyint | No | Draft=1 / Completed=2 / Cancelled=3; CHECK InvoiceStatus IN (1,2,3) |
| CurrencyCode | char(3) | No | JOD for current project |
| SubtotalAmount | decimal(18,3) | No | Pre-discount subtotal |
| DiscountAmount | decimal(18,3) | No | Total applied discounts |
| FinalAmount | decimal(18,3) | No | Final payable amount at approved precision |
| CreatedAtUtc | datetime2(3) | No | UTC |
| CompletedAtUtc | datetime2(3) | Yes | UTC |
| CancelledAtUtc | datetime2(3) | Yes | UTC |
| CancelledByEmployeeId | uniqueidentifier | Yes | Actor |
| CancellationReason | nvarchar(1000) | Yes | Required for cancellation |
| OperationId | uniqueidentifier | No | Idempotent sale completion |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Unique InvoiceNumber and unique SequenceYear + SequenceNumber.
- FK CashierShift; restrict delete.
- Invoice completion requires an open shift, available stock and confirmed full payment.
- Completed invoice values and references are immutable; correction uses an approved cancellation/return process.
- Historical invoice line snapshots remain valid even if the current product is deactivated or renamed.
- Tax remains placeholder only; no tax calculation fields are introduced beyond approved placeholders.

### 5.3 `sales.SalesInvoiceLines` — Branch authoritative; Central immutable history

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SalesInvoiceLineId | uniqueidentifier | No | PK; UUID v4 |
| LineNumber | int | No | Positive, stable display/print order within the invoice |
| SalesInvoiceId | uniqueidentifier | No | FK → SalesInvoices |
| ProductId | uniqueidentifier | No | Product GUID |
| ProductUnitId | uniqueidentifier | No | Product unit GUID |
| SKU | nvarchar(60) | No | Historical SKU snapshot |
| ProductNameAr | nvarchar(200) | No | Historical Arabic product name snapshot |
| ProductNameEn | nvarchar(200) | No | Historical English product name snapshot |
| UnitNameAr | nvarchar(80) | No | Historical Arabic selling-unit name snapshot |
| UnitNameEn | nvarchar(80) | No | Historical English selling-unit name snapshot |
| UnitCode | nvarchar(30) | No | Historical selling-unit code snapshot |
| Quantity | decimal(18,3) | No | Sold quantity |
| BaseQuantity | decimal(18,3) | No | Converted inventory quantity |
| ConversionFactorSnapshot | decimal(18,6) | No | Conversion used at sale |
| UnitPrice | decimal(18,3) | No | Approved unit price snapshot |
| GrossLineAmount | decimal(18,3) | No | Quantity × unit price before discount |
| DiscountAmount | decimal(18,3) | No | Line-level discount total |
| NetLineAmount | decimal(18,3) | No | Final line amount |
| WeightSource | tinyint | Yes | Scale / Manual; used for weighed products |
| ManualWeightEnteredByEmployeeId | uniqueidentifier | Yes | Required when WeightSource = Manual |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Invoice → Lines is 1:N.
- Unique `(SalesInvoiceId, LineNumber)`; `LineNumber > 0` and remains stable after invoice completion.
- Expose alternate key `(SalesInvoiceLineId, ProductId, ProductUnitId)` for exact same-product/unit dependent rows, including batch issues.
- `ProductId` + `ProductUnitId` must identify the same row in the Branch-local read-only `catalog.ProductUnits` projection. Enforce this with a composite FK; the referenced projection exposes a unique alternate key on `(ProductId, ProductUnitId)`. Delete behavior is Restrict/No Action.
- `Quantity > 0`, `BaseQuantity > 0`, and `ConversionFactorSnapshot > 0`.
- `UnitPrice`, `GrossLineAmount`, `DiscountAmount` and `NetLineAmount` are non-negative; `DiscountAmount <= GrossLineAmount`; `NetLineAmount = GrossLineAmount - DiscountAmount`.
- Configured ProductUnit quantity precision is enforced by the Domain/Application boundary; SQL checks enforce positive persisted quantities.
- `WeightSource` is nullable; stable values are `1 = Scale` and `2 = Manual`. SQL CHECK permits only NULL, 1 or 2. `ManualWeightEnteredByEmployeeId` is required exactly when `WeightSource = 2`, and must be NULL for NULL/Scale. Application validation additionally ensures Scale/Manual is used only for a weighed product and that the actor is an eligible Branch employee.
- Historical product name, SKU, unit name/code, conversion, price and discount values are snapshots; never recompute them from current Catalog/Pricing.
- Central keeps an immutable synchronized projection of each Branch invoice and its lines. Each projected row retains `SourceBranchId` and the original source record GUID; a unique `(SourceBranchId, SourceRecordId)` key makes synchronization idempotent. Central is not an editable authority.

### 5.4 `sales.SalesInvoiceLineAttributeSnapshots` — Branch authoritative; Central immutable history

This table preserves only product attributes that have an actual value at the instant the sale is completed. It is historical invoice data, not a live link to the current product catalogue.

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SalesInvoiceLineAttributeSnapshotId | uniqueidentifier | No | PK; UUID v4 |
| SalesInvoiceLineId | uniqueidentifier | No | FK → SalesInvoiceLines |
| AttributeCode | nvarchar(80) | No | Stable attribute code snapshot |
| AttributeNameAr | nvarchar(120) | No | Historical Arabic attribute name |
| AttributeNameEn | nvarchar(120) | No | Historical English attribute name |
| ValueType | tinyint | No | Text / Number / Boolean / Date snapshot |
| TextValueAr | nvarchar(2000) | Yes | Arabic text snapshot; paired with TextValueEn |
| TextValueEn | nvarchar(2000) | Yes | English text snapshot; paired with TextValueAr |
| NumberValue | decimal(18,6) | Yes | Numeric value snapshot |
| BooleanValue | bit | Yes | Boolean value snapshot |
| DateValue | date | Yes | Date value snapshot |
| DisplayOrder | int | No | Non-negative invoice display order |

**Constraints and invariants**
- Invoice line → attribute snapshots is 1:N; every snapshot belongs to exactly one local SalesInvoiceLine.
- Unique `SalesInvoiceLineId + AttributeCode`; one snapshot per defined attribute on a sold line.
- Snapshot only attributes whose product value is present and valid at sale completion; do not create rows for unset definitions.
- Exactly one logical value group is populated: both TextValueAr and TextValueEn, or exactly one of NumberValue, BooleanValue or DateValue. A half-populated text pair is invalid.
- Stable `ValueType` codes are `1 = Text`, `2 = Number`, `3 = Boolean`, and `4 = Date`; these codes are shared with the catalogue definition contract and must never be silently reassigned.
- A SQL CHECK enforces the exact `ValueType`-to-value-group match in this row: 1 requires both text columns and all other groups NULL; 2 requires only NumberValue; 3 requires only BooleanValue; 4 requires only DateValue. Unknown codes and partial/multiple groups are rejected.
- `DisplayOrder >= 0` is enforced by SQL CHECK.
- Application/Domain validation repeats the type/value validation and validates the snapshot against the source product value at sale completion. Do not add an FK to the current ProductAttributeDefinitions table; current definitions may be renamed, deactivated or otherwise changed after sale.
- Rows are immutable after invoice completion. Corrections use the approved invoice cancellation/return process; never rewrite historical snapshots.
- Central keeps an immutable synchronized projection of these snapshots, retaining `SourceBranchId` and the original snapshot GUID with a unique `(SourceBranchId, SourceRecordId)` idempotency key. The Central projection has only local FKs to its own projected invoice-line row; it has no FK to the mutable Central product catalogue.

### 5.5 `sales.SalesInvoiceDiscounts` — Branch authoritative; Central immutable history

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SalesInvoiceDiscountId | uniqueidentifier | No | PK; UUID v4 |
| SalesInvoiceId | uniqueidentifier | No | FK → SalesInvoices |
| SalesInvoiceLineId | uniqueidentifier | Yes | Optional FK → SalesInvoiceLines; null for basket-level discount |
| DiscountSourceType | tinyint | No | ProductPromotion / BasketPromotion / Coupon |
| SourceDefinitionId | uniqueidentifier | Yes | Promotion/Coupon GUID |
| SourceVersion | bigint | Yes | Applied publication/version reference |
| DiscountDescription | nvarchar(300) | No | Historical display description |
| DiscountAmount | decimal(18,3) | No | Actual applied amount |
| AppliedAtUtc | datetime2(3) | No | UTC |

**Constraints**
- FK to invoice and optional invoice line.
- SourceDefinitionId is a GUID reference to central promotion/coupon definition; Branch has local approved projection when applied Offline. SourceVersion remains nullable where the applied source has no separately published version reference.
- `DiscountSourceType` uses the stable TD-34 codes: `ProductPromotion=1`, `BasketPromotion=2` and `Coupon=3`.
- A row with SalesInvoiceLineId set records a line-scoped discount component. Product-promotion and line-scoped coupon components must sum exactly to the corresponding SalesInvoiceLines.DiscountAmount before invoice completion; these rows document the already snapshotted line discount and must not be added to invoice totals a second time.
- A row with SalesInvoiceLineId NULL records a basket-level discount component. Its amount is included once in the invoice discount total and must reconcile exactly to the sum of its immutable SalesInvoiceDiscountLineAllocations rows.
- Across line-scoped and basket-level discount rows, the sum of DiscountAmount must equal SalesInvoices.DiscountAmount exactly before completion.
- Duplicate application of the same discount identity to the same transaction scope is prohibited. A product promotion may apply to multiple different eligible invoice lines where the approved promotion rules permit it; the same promotion cannot be applied twice to the same line.
- The Branch Domain records the calculated, already-approved discount snapshots; it does not decide promotion eligibility, precedence, stacking or reward calculation. Those belong to the approved versioned Pricing/Promotions application contract.

 
**Owner-approved basket-discount allocation policy (2026-12-03)**

- Each basket-level discount is allocated only across the invoice lines eligible for that specific discount, using each eligible line's net amount immediately before that basket-level discount as the proportional basis. The basis is the line gross amount less the line-level discount and all earlier basket discounts in the approved promotion order; ineligible lines receive no share.
- Each line's allocated share of every applicable basket-level discount is captured as an immutable sale-time snapshot. Returns use the original line-level discount plus the line's saved basket-discount allocations; they must not recalculate an old allocation from current promotion rules, prices or catalogue data.
- For a partial return, `SalesReturnLines.OriginalDiscountSnapshot` stores the incremental portion of the original line-level discount plus all saved basket allocations attributable to the returned quantity. Calculate it as the difference between the cumulative discount attributable to the quantity returned so far and the cumulative discount attributable before this return; calculate from the combined saved discount total at the original line and persist at `decimal(18,3)` precision. This aggregate cumulative method prevents independent component rounding and ensures all partial returns reconcile to the original line plus basket discounts. Never reconstruct basket allocations from current promotion data.
- Separate basket-level discounts retain separate source identity and eligibility scope. A line may receive allocations from multiple basket-level discounts only when the approved promotion/coupon rules permit those discounts to combine.
- The allocation must reconcile exactly to the source basket-level discount amount. For values persisted at `decimal(18,3)`, use deterministic largest-remainder apportionment in units of `0.001` JOD: calculate each exact proportional share at full available precision, assign the whole `0.001` units below each share, then distribute the remaining units to lines in descending fractional-remainder order until the allocated total equals the source discount exactly. Ties are resolved by ascending `LineNumber`, then ascending `SalesInvoiceLineId` as a stable final tie-breaker. This is aggregate-preserving apportionment to the approved storage unit, not independent rounding of each component; do not round intermediate prices, discounts or calculation values. The approved physical representation is `sales.SalesInvoiceDiscountLineAllocations` in TD-32G §17, including the invoice-scoped composite foreign keys.
- The logical policy and physical allocation-table mapping are separately owner-approved. This does not close the schema activation gate for EF Core mappings, DDL or migrations; those remain prohibited until explicit activation.

### 5.5.1 `sales.SalesInvoiceDiscountLineAllocations` — Branch authoritative; Central immutable history

This is the immutable line-level allocation snapshot for each basket-level invoice discount. It is created during the same invoice-completion transaction as the source discount and invoice lines.

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SalesInvoiceDiscountLineAllocationId | uniqueidentifier | No | PK; Guid v4 |
| SalesInvoiceId | uniqueidentifier | No | Owning invoice; participates in both composite local FKs |
| SalesInvoiceDiscountId | uniqueidentifier | No | Local FK → SalesInvoiceDiscounts |
| SalesInvoiceLineId | uniqueidentifier | No | Local FK → SalesInvoiceLines |
| AllocationBasisAmount | decimal(18,3) | No | Eligible line net amount immediately before this specific basket discount; must be positive |
| AllocatedAmount | decimal(18,3) | No | Non-negative share of this specific basket discount |

**Keys, constraints and transaction rules**
- Unique `(SalesInvoiceDiscountId, SalesInvoiceLineId)`; one invoice discount allocates at most one row to a given invoice line.
- Add alternate keys on `SalesInvoiceDiscounts(SalesInvoiceDiscountId, SalesInvoiceId)` and `SalesInvoiceLines(SalesInvoiceLineId, SalesInvoiceId)`.
- Composite local FKs `(SalesInvoiceDiscountId, SalesInvoiceId)` → `SalesInvoiceDiscounts(SalesInvoiceDiscountId, SalesInvoiceId)` and `(SalesInvoiceLineId, SalesInvoiceId)` → `SalesInvoiceLines(SalesInvoiceLineId, SalesInvoiceId)` prevent cross-invoice allocation.
- Enforce `AllocationBasisAmount > 0` and `AllocatedAmount >= 0`. Zero allocation is valid for an eligible line whose exact proportional share is below the persisted precision unit.
- Only eligible lines for the specific basket discount receive allocation rows. Each basket discount retains its own source identity and eligibility scope.
- For each basket discount, the sum of AllocatedAmount must equal the source SalesInvoiceDiscounts.DiscountAmount exactly. Validate this aggregate invariant in the sale-completion transaction; it cannot be guaranteed by a row-local CHECK.
- Use deterministic largest-remainder apportionment in units of 0.001 JOD, with ties by ascending invoice LineNumber then SalesInvoiceLineId. Do not round intermediate calculations or independently round each component.
- Insert allocation rows in the same Branch transaction as the completed invoice, invoice discounts, payment allocations, inventory issues and Outbox record. Rows are immutable after completion.
- Returns use the saved allocations for the original invoice line; never recalculate historical basket-discount shares from current promotion, price or catalogue state.
- Central stores an immutable synchronized projection and does not recalculate or edit allocations.

### 5.6 `sales.SalesInvoiceBatchIssues` and `CompositeSaleComponentIssues` — Branch authoritative; Central immutable history

**`SalesInvoiceBatchIssues`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SalesInvoiceBatchIssueId | uniqueidentifier | No | PK; UUID v4 |
| SalesInvoiceLineId | uniqueidentifier | No | Part of composite FK → SalesInvoiceLines(SalesInvoiceLineId, ProductId, ProductUnitId) |
| ProductId | uniqueidentifier | No | Copied from the immutable original SalesInvoiceLines row; part of both same-product/unit composite FKs |
| ProductUnitId | uniqueidentifier | No | Copied from the immutable original SalesInvoiceLines row; part of both same-product/unit composite FKs |
| InventoryBatchId | uniqueidentifier | No | Part of composite FK → local InventoryBatches(InventoryBatchId, ProductId, ProductUnitId) |
| QuantityIssued | decimal(18,3) | No | Positive quantity |
| UnitCostSnapshot | decimal(18,3) | No | Actual batch unit cost |
| CostAmount | decimal(18,3) | No | Quantity × actual batch cost |

**`CompositeSaleComponentIssues`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CompositeSaleComponentIssueId | uniqueidentifier | No | PK; UUID v4 |
| SalesInvoiceLineId | uniqueidentifier | No | FK → composite product invoice line |
| ComponentProductId | uniqueidentifier | No | Component Product GUID |
| ComponentProductUnitId | uniqueidentifier | No | Component unit GUID |
| InventoryBatchId | uniqueidentifier | No | FK → local InventoryBatches |
| QuantityConsumed | decimal(18,3) | No | Actual component quantity |
| UnitCostSnapshot | decimal(18,3) | No | Actual component batch cost |
| CostAmount | decimal(18,3) | No | Quantity × component batch cost |

**Constraints and indexes**
- `SalesInvoiceBatchIssues` exposes alternate key `(SalesInvoiceBatchIssueId, SalesInvoiceLineId)` for return-lineage enforcement.
- `SalesInvoiceBatchIssues` has composite NO ACTION FKs `(SalesInvoiceLineId, ProductId, ProductUnitId)` → `SalesInvoiceLines(SalesInvoiceLineId, ProductId, ProductUnitId)` and `(InventoryBatchId, ProductId, ProductUnitId)` → `inventory.InventoryBatches(InventoryBatchId, ProductId, ProductUnitId)`. Both prove that the issued batch belongs to the exact sold product and unit; the helper columns are immutable copies from the invoice line.
- `CompositeSaleComponentIssues` has composite NO ACTION FK `(InventoryBatchId, ComponentProductId, ComponentProductUnitId)` → `inventory.InventoryBatches(InventoryBatchId, ProductId, ProductUnitId)`. Component identity remains distinct from the composite parent product.
- Each normal invoice line's batch issue quantities sum to its inventory base quantity.
- Composite component issue rows record the actual component quantities and costs consumed; the composite invoice line retains the single approved total selling price.
- FIFO applies to non-expiry-tracked products; FEFO applies to expiry-tracked products. Expired/quarantined/reserved stock cannot be issued.
- COGS is derived from actual batch issue costs and never from average product cost.

### 5.7 `sales.SalePaymentAllocations` — Branch authoritative; Central financial history

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SalePaymentAllocationId | uniqueidentifier | No | PK; UUID v4 |
| SalesInvoiceId | uniqueidentifier | No | FK → SalesInvoices |
| PaymentTransactionId | uniqueidentifier | No | Local Payments transaction GUID |
| PaymentMethodId | uniqueidentifier | No | Approved payment-method GUID/projection |
| AllocatedAmount | decimal(18,3) | No | Positive allocation |
| AllocationStatus | tinyint | No | Pending / Confirmed / Failed / Reversed |
| AllocatedAtUtc | datetime2(3) | No | UTC |
| OperationId | uniqueidentifier | No | Idempotency key |

**Constraints**
- Invoice → payment allocations is 1:N.
- Every allocation requires a non-null Branch-local `payments.PaymentTransactions.PaymentTransactionId`, including cash tender; cash is represented by a Branch PaymentTransactions row and is not an exception to the FK.
- Confirmed allocations must sum exactly to the full final invoice amount before invoice completion.
- Failed/pending/unconfirmed electronic allocation does not complete the sale.
- Split cash/electronic tender is supported; no remaining balance/credit record is created.
- Payment transaction details and provider confirmation remain owned by Payments & Refunds.

### 5.8 `sales.InvoicePrintRecords` — Branch

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| InvoicePrintRecordId | uniqueidentifier | No | PK; UUID v4 |
| SalesInvoiceId | uniqueidentifier | No | FK → SalesInvoices |
| PrintedByEmployeeId | uniqueidentifier | No | Actor |
| PrintedAtUtc | datetime2(3) | No | UTC |
| PrintType | tinyint | No | Original / Reprint |
| CopySequence | int | No | Monotonic per invoice |
| DeviceId | uniqueidentifier | Yes | Printer/POS device GUID |

**Constraints**
- Reprint records reference the same SalesInvoiceId and InvoiceNumber; they never allocate a new sequence or inventory movement. The immutable rendered invoice artifact is stored as a versioned object in managed object storage, with SHA-256 content hash and metadata linking the invoice, document version, locale/template version, print record and creation time. Retention follows the legally validated retention matrix; no fixed duration is introduced.

## 6. Invoice cancellation

### 6.1 `sales.InvoiceCancellationRequests` — Branch request origin; Central review copy

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| InvoiceCancellationRequestId | uniqueidentifier | No | PK; generated at Branch and preserved centrally |
| SalesInvoiceId | uniqueidentifier | No | Invoice GUID |
| RequestedByEmployeeId | uniqueidentifier | No | Branch actor |
| RequestedAtUtc | datetime2(3) | No | UTC |
| Reason | nvarchar(1000) | No | Required reason |
| RequestStatus | tinyint | No | Submitted=1 / Approved=2 / Rejected=3 / Expired=4 / Applied=5; CHECK RequestStatus IN (1,2,3,4,5) |
| RowVersion | rowversion | No | Concurrency token |

### 6.2 `sales.InvoiceCancellationDecisions` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| InvoiceCancellationDecisionId | uniqueidentifier | No | PK; UUID v4 |
| InvoiceCancellationRequestId | uniqueidentifier | No | FK → Central request copy; UNIQUE so one final decision exists per request |
| Decision | tinyint | No | Approve / Reject |
| Reason | nvarchar(1000) | No | Central decision reason |
| DecidedByUserId | uniqueidentifier | No | Central actor |
| DecidedAtUtc | datetime2(3) | No | UTC |

**Rules**
- Unpaid invoice cancellation follows branch permissions and approved workflow.
- Paid invoice cancellation requires Central approval and recorded reason.
- Central records exactly one final decision per request; enforce UNIQUE on InvoiceCancellationDecisions.InvoiceCancellationRequestId. A reconsideration after rejection requires a new cancellation request, preserving the prior request and decision. Central decision is sent to Branch as an authorized command; Branch applies the request status and any required compensating inventory/payment effects atomically within its local boundaries.
- RequestStatus meanings: Submitted=1 means pending Central authorization; Approved=2 and Rejected=3 reflect the Central decision; Expired=4 means the request expired before application; Applied=5 means Branch successfully applied the approved decision and all required local compensations. Approval alone never means the invoice has been cancelled.

## 7. Returns, inspection and exchanges

### 7.1 `sales.SalesReturns` and `SalesReturnLines` — Branch authoritative; Central synchronized history

**`SalesReturns`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SalesReturnId | uniqueidentifier | No | PK; UUID v4 |
| ReturnReference | nvarchar(50) | No | Unique Branch return reference |
| OriginalSalesInvoiceId | uniqueidentifier | Yes | Original invoice GUID; null only for Central-approved exception |
| CustomerId | uniqueidentifier | Yes | Customer GUID where identified |
| ReturnStatus | tinyint | No | Requested=1 / PendingInspection=2 / Inspected=3 / DispositionPending=4 / Completed=5 / Rejected=6; CHECK ReturnStatus IN (1,2,3,4,5,6) |
| RecordedByEmployeeId | uniqueidentifier | No | Authorized Branch employee |
| RecordedAtUtc | datetime2(3) | No | UTC |
| Reason | nvarchar(1000) | No | Return reason |
| RowVersion | rowversion | No | Concurrency token |

**`SalesReturnLines`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SalesReturnLineId | uniqueidentifier | No | PK; UUID v4 |
| SalesReturnId | uniqueidentifier | No | FK → SalesReturns |
| OriginalSalesInvoiceLineId | uniqueidentifier | Yes | Original line GUID; required for normal return |
| ProductId | uniqueidentifier | No | Product GUID |
| ProductUnitId | uniqueidentifier | No | Unit GUID |
| ReturnedQuantity | decimal(18,3) | No | Positive returned quantity/weight |
| OriginalUnitPriceSnapshot | decimal(18,3) | No | Original sale price |
| OriginalDiscountSnapshot | decimal(18,3) | No | Incremental discount amount attributed to this returned quantity, including the original line discount and saved basket-discount allocations |
| EligibleRefundAmount | decimal(18,3) | No | Amount attributable to returned portion |
| RowVersion | rowversion | No | Concurrency token |

**Owner-approved return-document decision (2026-12-01)**

- A POS return is recorded through the existing `sales.SalesReturns` header and `sales.SalesReturnLines`; it is not issued as a new sales invoice or a separate return invoice.
- The original completed `SalesInvoices` and `SalesInvoiceLines` remain unchanged and immutable. A return references the original invoice and original invoice line; it does not rewrite sold quantities, prices, discounts, totals, payment allocations or the original invoice number.
- `ReturnReference` identifies the return record. Creating a return does not allocate or consume an `InvoiceSequences` number.
- The return record is the operational/financial record of the returned items. Refund execution remains a separate Payments & Refunds operation linked to the return and original successful tenders, subject to the approved cash-refund and Central-approval rules. A recorded return does not by itself mean that cash has already been paid.
- Keep three concepts distinct: the returned/eligible return value, the amount actually refunded (which may be partial or pending), and the inventory value/quantity restored after inspection and disposition. They must not be treated as interchangeable.
- Sales reporting derives net sales from completed sales and their associated return records; it must not achieve the return by editing the original invoice. Refund cash-drawer entries are reported separately as cash movements.
- This decision does not create a new table: it confirms the use of the already-defined `SalesReturns` and `SalesReturnLines` records.

**Owner-approved concurrent-return protection (2026-12-03)**

- All normal returns against an original invoice must serialize on that invoice's Branch-local `SalesInvoices` row. At the start of the return-creation transaction, acquire an update lock with SQL Server `UPDLOCK, HOLDLOCK` by selecting the original invoice using its primary key. The lock must remain held until the transaction commits or rolls back.
- Only after acquiring that lock, calculate the cumulative quantity/weight already returned for each affected original invoice line from persisted `SalesReturns` / `SalesReturnLines` records, then validate the requested quantities against the remaining eligible sold quantities. Do not calculate the prior-return totals before acquiring the invoice lock.
- Persist the return header and all return lines in that same transaction. The invoice lock must not be released between the cumulative-return check and persistence of the new return. Any validation or persistence failure rolls back the entire return operation.
- Every Branch Application use case that creates a normal return must follow this same protocol; no alternate write path may insert return lines while bypassing the original-invoice lock. The protocol serializes returns for one invoice while allowing returns for different invoices to proceed independently.
- This is a transaction/concurrency contract, not permission to add EF Core mappings, DDL or migrations. The SQL Server query/transaction implementation, supporting query indexes, rollback behavior and concurrent-request proof remain implementation and acceptance-test gates. Central remains a synchronized projection and does not execute Branch return transactions.

### 7.2 `sales.SalesReturnBatchAllocations` — Branch authoritative; Central synchronized history

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SalesReturnBatchAllocationId | uniqueidentifier | No | PK; UUID v4 |
| SalesReturnLineId | uniqueidentifier | No | Part of composite FK → SalesReturnLines(SalesReturnLineId, OriginalSalesInvoiceLineId) |
| SalesInvoiceBatchIssueId | uniqueidentifier | No | Part of composite FK → original SalesInvoiceBatchIssues(SalesInvoiceBatchIssueId, SalesInvoiceLineId) |
| OriginalSalesInvoiceLineId | uniqueidentifier | No | Immutable source-line GUID copied from the associated SalesReturnLines row; required so an allocation can only target an issue from that exact original invoice line |
| ReturnedQuantity | decimal(18,3) | No | Portion returned from this original batch issue |
| UnitCostSnapshot | decimal(18,3) | No | Original batch cost |
| CostAmount | decimal(18,3) | No | Returned quantity × original cost |

**Constraints**
- `SalesReturnLines` exposes alternate key `(SalesReturnLineId, OriginalSalesInvoiceLineId)`; `SalesInvoiceBatchIssues` exposes alternate key `(SalesInvoiceBatchIssueId, SalesInvoiceLineId)`.
- `SalesReturnBatchAllocations` has two required composite NO ACTION FKs: `(SalesReturnLineId, OriginalSalesInvoiceLineId)` → `SalesReturnLines(SalesReturnLineId, OriginalSalesInvoiceLineId)` and `(SalesInvoiceBatchIssueId, OriginalSalesInvoiceLineId)` → `SalesInvoiceBatchIssues(SalesInvoiceBatchIssueId, SalesInvoiceLineId)`. This proves the selected original batch issue belongs to the exact original invoice line on the return line.
- `OriginalSalesInvoiceLineId` is non-null on every batch allocation. Approved no-invoice exception returns may not create original-invoice batch allocations.
- A return line may map to multiple original batch issues.
- Sum of batch allocations equals returned quantity after unit conversion.
- An inspected sellable returned quantity is restored through a new Branch batch at the accepted destination, using its actual historical batch cost and preserving provenance to the original sale and contributing batch issues; never reopen or increase a depleted, transferred or closed original batch. Batch creation, disposition and inventory movement/balance update commit atomically.
- Cumulative returned quantity/weight cannot exceed the eligible original sold quantity after prior returns.
- Original price, discount and batch cost are preserved; no current price or average cost is substituted.
- `OriginalDiscountSnapshot` includes the original line-level discount plus the sale-time basket-discount allocation(s) saved for that invoice line; partial-return calculations apportion this complete original line discount across cumulative returned quantity without consulting current promotion definitions.

### 7.3 `sales.SalesReturnInspections` — Branch execution; Central synchronized history

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SalesReturnInspectionId | uniqueidentifier | No | PK; UUID v4 |
| SalesReturnLineId | uniqueidentifier | No | FK → SalesReturnLines |
| InspectedQuantity | decimal(18,3) | No | Positive inspected portion; total across inspections cannot exceed returned quantity |
| InspectionOutcome | tinyint | No | Sellable / QuarantineOrReview / DamagedOrExpired |
| InspectionNotes | nvarchar(1000) | Yes | Findings |
| InspectedByEmployeeId | uniqueidentifier | No | Authorized inspector |
| InspectedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

### 7.4 `sales.SalesReturnDispositions` — Branch execution; Central synchronized history

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SalesReturnDispositionId | uniqueidentifier | No | PK; UUID v4 |
| SalesReturnLineId | uniqueidentifier | No | FK → SalesReturnLines |
| SalesReturnInspectionId | uniqueidentifier | No | FK to the matching inspection row through composite key (SalesReturnInspectionId, SalesReturnLineId) |
| DispositionType | tinyint | No | ReturnToSellableStock / Quarantine / AwaitCentralDisposalApproval |
| Quantity | decimal(18,3) | No | Positive disposition quantity |
| InventoryMovementId | uniqueidentifier | Yes | Local inventory movement GUID when posted |
| InventoryQuarantineId | uniqueidentifier | Yes | Local quarantine GUID when quarantined |
| InventoryDisposalRequestId | uniqueidentifier | Yes | Original Branch-generated `inventory.InventoryDisposalRequests.InventoryDisposalRequestId`, preserved unchanged in the Central synchronized history copy; NULL when no disposal request was submitted |
| DecidedByEmployeeId | uniqueidentifier | No | Authorized verifier/actor |
| DispositionAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- No returned quantity is sellable before inspection.
- Sellable items return to stock only after inspection confirms eligibility and the corresponding Inventory movement is committed.
- Unresolved items remain isolated/quarantined.
- Damaged/expired items remain isolated until Central approves disposal; Branch records actual destruction separately in Inventory.
- Each disposition belongs to exactly one inspection row through composite FK `(SalesReturnInspectionId, SalesReturnLineId)`; the inspection table exposes a unique alternate key on the same columns.
- Cumulative disposition quantity per inspection cannot exceed that inspection's InspectedQuantity; enforce transactionally with concurrency control, not a row-local CHECK.
- Application validation permits ReturnToSellableStock only for Sellable inspection, Quarantine only for QuarantineOrReview or DamagedOrExpired, and AwaitCentralDisposalApproval only for DamagedOrExpired.
- Disposition quantities cannot exceed the inspected portion or the returned line quantity.

### 7.5 `sales.SalesReturnExceptionDecisions` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SalesReturnExceptionDecisionId | uniqueidentifier | No | PK; UUID v4 |
| SalesReturnId | uniqueidentifier | No | Central return GUID |
| Decision | tinyint | No | Approve / Reject |
| Reason | nvarchar(1000) | No | Central exception decision |
| DecidedByUserId | uniqueidentifier | No | Central actor |
| DecidedAtUtc | datetime2(3) | No | UTC |

A return without an original invoice is an exception and must be referred to Central before processing proceeds.

### 7.6 `sales.ExchangeLinks` — Branch authoritative; Central synchronized history

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ExchangeLinkId | uniqueidentifier | No | PK; UUID v4 |
| SalesReturnId | uniqueidentifier | No | FK → SalesReturns |
| ReplacementSalesInvoiceId | uniqueidentifier | No | FK → SalesInvoices |
| LinkedAtUtc | datetime2(3) | No | UTC |
| LinkedByEmployeeId | uniqueidentifier | No | Actor |
| PriceDifferenceAmount | decimal(18,3) | No | Difference snapshot; settlement uses Payments allocation/refund rules |

**Constraints**
- An exchange is a linked return plus a separate replacement invoice.
- Replacement sale receives its own invoice number, stock movements and payment allocations.
- Any price difference is handled through payment/refund allocations; no credit balance is created.

## 8. Payment, refund and loyalty boundaries

- SalePaymentAllocations references Payments transactions but does not own provider attempts or provider confirmation.
- A completed POS sale earns loyalty points only after sale completion and confirmed payment; loyalty ledger owns the points posting.
- A return causes loyalty reversals/adjustments in CRM according to the returned portion/value and approved rules.
- Refunds are separate Payments records linked to the original invoice/return; cumulative successful refund cannot exceed amount successfully paid.
- A return may have no refund or one/more partial refund records. Payment/refund status never overwrites return inspection/disposition status.
- All customer refunds are paid in cash from the Branch cash drawer, regardless of the original payment method. If the original invoice included an electronic payment allocation, Central approval and a recorded reason are required before cash is released. The refund remains linked to the original successful payment transaction(s) for cumulative refund-limit enforcement; no customer refund is executed through the original bank terminal or online payment provider. Cash payouts are recorded in `sales.CashDrawerTransactions`.

## 9. Requirement traceability

| Approved requirement/decision | Schema support |
|---|---|
| POS-01, POS-14, POS-15 | CashierShifts, CashDrawerTransactions, CashDrawerReconciliations |
| POS-06, POS-07 | SuspendedSales and SuspendedSaleLines; reprice on resume |
| POS-09, P11 | SalePaymentAllocations with full-total confirmation and split tender |
| POS-10, POS-11 | InvoiceSequences, SequenceYear, unique InvoiceNumber |
| POS-12 | InvoiceCancellationRequests and Central decisions for paid cancellation |
| POS-13 | InvoicePrintRecords |
| POS-17, POS-19 | Batch issue/Inventory integration; available sellable stock only |
| POS-18 | Immutable invoice and line/discount snapshots |
| POS-20 | WeightSource and manual-entry actor snapshot |
| PMT-06–PMT-16, RET-02–RET-07 | SalesReturns, lines, batch allocations, inspections, dispositions, exception decisions and exchanges |
| GAP-01–GAP-03 | Batch cost snapshots, composite component issue, quantity precision and amount rounding |
| GAP-08 | Pending inspection, quarantine, Central disposal approval and Branch execution evidence |
| EXC-01 | ExchangeLinks with separate replacement invoice |

## 10. Implementation risks and acceptance tests

1. Invoice-number gap policy is approved: gaps are allowed; a committed/allocated number is never reused. Verify transactional sequence allocation and failure recovery with SQL Server integration tests.
2. Prove the local atomic completion boundary across invoice, batch issues, inventory movements, payment allocations and Outbox; sale state and its Outbox message must commit in the same Branch transaction.
3. **Resolved design decision:** never reopen or increase a depleted, transferred or closed original batch. Restore an inspected sellable return quantity through a new Branch batch at the accepted destination, with immutable original quantity/cost snapshot and provenance to the original sale and contributing batch issues through `SalesReturnBatchAllocations` and return/movement source references. Use the actual historical batch cost; do not infer FIFO/FEFO or substitute current product cost. Implement and test the atomic transaction, concurrency and lineage rules in TD-32G.
4. Implement the approved per-return-line/per-quantity inspection split (sellable versus quarantined) and prove quantity aggregation and disposition caps with tests.
5. Implement the approved compensating/refund workflow for paid cancellation; the original sale/payment remains immutable, and reversal plus Outbox effects must be idempotent and recoverable.
6. Complete local persistence/replay for Central cancellation and exception decisions when a Branch is offline; sensitive actions remain blocked until Central authorization is available.
7. **Resolved design direction:** use versioned rendered invoice artifacts with SHA-256 metadata; reprint uses the retained invoice snapshot/document version and never creates a new invoice, sequence number, payment or stock movement. Print/reprint actor, device, time, version and result are audited. Retention duration remains subject to the legally validated retention matrix; implement storage, integrity and print-audit tests.
8. Enforce one active shift per cashier per Branch regardless of POS device; prove concurrent-start uniqueness and cross-device rejection with SQL Server integration tests.
9. Enforce the owner-approved original-invoice locking protocol for returns: acquire `UPDLOCK, HOLDLOCK` on the original `SalesInvoices` row before reading cumulative prior return quantities, then persist the return header/lines in the same transaction. Prove with SQL Server integration tests that two concurrent returns against the same invoice cannot exceed the eligible sold quantity, that separate invoices remain independent, and that failures roll back without partial return records.

## 11. Approval boundary and next step

TD-20 specifies POS, Sales, Returns and Exchanges only. It does not create SQL tables, EF Core entities, DDL or migrations. The next detailed group is Payments & Refunds, followed by Online Orders, Customer/Loyalty/Fulfillment, Expenses/Maintenance, Alerts/Audit and Reporting.

**No SQL table, EF Core entity, DDL or migration is created by this document.**


## 10.1 Approved snapshot and return-design clarifications — 2026-12-02

The earlier open wording in items 3 and 7 above is superseded by the owner-approved decisions recorded in TD-32G §5–§6.1. The decisions are closed at the design level; their persistence, transaction, concurrency, lineage, artifact-integrity and retention-policy tests remain implementation gates. This clarification does not authorize DDL, EF mappings or migrations.


## 10.2 Owner-approved invoice attribute snapshot lifecycle — 2026-12-02

The owner approved the following completion-time contract for §5.4:

1. Snapshot creation occurs only in the invoice-completion use case. Adding/editing a draft invoice line or changing a product never creates or rewrites invoice attribute snapshots.
2. The Application layer resolves the Branch-local catalogue projection at completion time, not when the line was first added. It supplies a completion snapshot input keyed by the exact SalesInvoiceLineId; this avoids ambiguity when the same ProductId appears on multiple invoice lines.
3. Include only attributes applicable to that product through the approved category-inheritance rules, whose definitions are active and whose product values are present and valid at completion. Inactive definitions and unset values are omitted. A text value is considered present only when its required localized pair is supplied and at least one localized value contains non-whitespace content; preserve the original supplied text rather than trimming or silently rewriting it. Number, Boolean and Date values are present according to their typed nullable value, so Boolean false and numeric zero are valid values.
4. Capture the attribute code, Arabic/English names, value type, typed value and the effective product-value DisplayOrder as they exist at completion. Do not substitute the live definition's display order when a product-specific value has its own order.
5. The Branch Domain aggregate validates the exact value group and creates the child snapshots as part of the same completion operation. The Branch transaction commits invoice completion, line snapshots, payment allocations, stock issues/movements and Outbox publication atomically. Any failure rolls back the whole completion.
6. Keep the existing SalesInvoiceLineAttributeSnapshots shape. Do not add a live-definition FK or a projection-version column in this decision. The resolved catalogue projection version may be included in diagnostic/audit telemetry, but it is not persisted as a new invoice snapshot field.
7. After completion, invoice lines and their attribute snapshots are immutable. Corrections use the approved cancellation/return workflow.

This is an approved Domain/Application lifecycle contract, not implementation evidence. The exact physical table and SQL typed-value CHECK remain as specified in §5.4 and must be covered by SQL Server tests.
