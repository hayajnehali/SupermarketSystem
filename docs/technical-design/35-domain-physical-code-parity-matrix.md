# TD-35 — Domain-to-Physical Numeric Code Parity Matrix

**Status:** Audit baseline — design mapping only; no SQL/EF implementation is implied  
**Date:** 2026-12-02  
**Authority:** TD-34 stable numeric code registry; TD-16, TD-18, TD-20, TD-21 and TD-32 physical supplements

## 1. Purpose and interpretation

This matrix links the currently inventoried persisted Domain enums to their owning physical columns. It distinguishes three separate facts:

1. **Domain value exists:** the current C# enum declares the value.
2. **Physical rule is specified:** the approved schema text describes the allowed values or a CHECK predicate.
3. **SQL constraint is implemented and tested:** this is not established by the current repository because there is no complete EF persistence/migration or deployed-schema implementation.

The names and predicates in this matrix are the current physical-design contracts cross-referenced to TD-34 §6 and the TD-32 supplements. They are required future SQL constraint names, not claims that SQL constraints have already been implemented. TD-38/TD-40 record the current physical mapping and static value-set comparison.

## 2. Current Domain enum to physical-column map

| Domain enum | Source file | Physical owner and column | Values | Physical specification | Required SQL CHECK name (design contract) |
|---|---|---|---|---|---|
| Central `ProductStatus` | `src/Central/Central.Domain/ProductCatalog/ProductStatus.cs` | Central `catalog.Products.ProductStatus` | Draft=1, Active=2, Inactive=3 | TD-32B §11 and TD-34 §6 specify `CK_Products_ProductStatus_Code` with `ProductStatus IN (1,2,3)` | `CK_Products_ProductStatus_Code` |
| Central `ProductUnitKind` | `src/Central/Central.Domain/ProductCatalog/ProductUnitKind.cs` | Central `catalog.ProductUnits.UnitKind` | Piece=1, Weight=2, Volume=3, Length=4, Package=5 | TD-32B §11 and TD-34 §6 specify `CK_ProductUnits_UnitKind_Code` with `UnitKind IN (1,2,3,4,5)` | `CK_ProductUnits_UnitKind_Code` |
| Branch `WarehouseLocationType` | `src/Branch/Branch.Domain/Inventory/Warehouses/WarehouseLocationType.cs` | Branch `inventory.WarehouseLocations.LocationType`; Central projection `inventory.WarehouseLocations.LocationType` | SalesFloor=1, Backroom=2, Refrigerator=3, Other=4 | TD-18 specifies `IN (1,2,3,4)`; TD-32L repeats the Central projection predicate | `CK_WarehouseLocations_LocationType_Code` |
| Branch `InventoryBatchStatus` | `src/Branch/Branch.Domain/Inventory/Stock/InventoryBatchStatus.cs` | Branch `inventory.InventoryBatches.BatchStatus`; Central projection `inventory.InventoryBatches.BatchStatus` | Active=1, Quarantined=2, Expired=3, Depleted=4, Closed=5 | TD-18 and TD-32L specify `IN (1,2,3,4,5)` | `CK_InventoryBatches_BatchStatus_Code` |
| Branch `InventoryMovementType` | `src/Branch/Branch.Domain/Inventory/Stock/InventoryMovementType.cs` | Branch `inventory.InventoryMovements.MovementType`; Central projection `inventory.InventoryMovements.MovementType` | Receipt=1, SaleIssue=2, SaleReturn=3, LocationTransfer=4, BranchTransferOut=5, BranchTransferIn=6, Quarantine=7, Disposal=8, StocktakeAdjustment=9, ManualAdjustment=10, Reversal=11, QuarantineRelease=12 | TD-18, TD-32L and TD-32M specify the 1–12 allowlist | `CK_InventoryMovements_MovementType_Code` |
| Branch `StockReservationStatus` | `src/Branch/Branch.Domain/Inventory/Reservations/StockReservationStatus.cs` | Branch `inventory.StockReservations.ReservationStatus`; Central projection `inventory.StockReservations.ReservationStatus` | Pending=1, Accepted=2, Released=3, Consumed=4, Rejected=5, Expired=6 | TD-18 and TD-32L specify `IN (1,2,3,4,5,6)` | `CK_StockReservations_ReservationStatus_Code` |
| Branch `StockReservationReleaseReason` | `src/Branch/Branch.Domain/Inventory/Reservations/StockReservationReleaseReason.cs` | Branch `inventory.StockReservations.ReleaseReason`; Central projection `inventory.StockReservations.ReleaseReason` | OrderCancelled=1, PaymentExpired=2, FulfillmentComplete=3, CentralCommand=4 | TD-18 lists symbolic reasons; TD-32L specifies nullable `ReleaseReason IN (1,2,3,4)` | `CK_StockReservations_ReleaseReason_Code` |
| Branch `CashierShiftStatus` | `src/Branch/Branch.Domain/Pos/Shifts/CashierShiftStatus.cs` | Branch `sales.CashierShifts.ShiftStatus`; Central synchronized history | Open=1, Closing=2, Closed=3 | TD-20, TD-32G and TD-34 §6 specify `CK_CashierShifts_ShiftStatus_Code` with `ShiftStatus IN (1,2,3)` | `CK_CashierShifts_ShiftStatus_Code` |
| Branch `CashDrawerTransactionType` | `src/Branch/Branch.Domain/Pos/Shifts/CashDrawerTransactionType.cs` | Branch `sales.CashDrawerTransactions.TransactionType`; Central synchronized history | OpeningFloat=1, CashSale=2, CashRefund=3, CashIn=4, CashOut=5, ApprovedAdjustment=6 | TD-20, TD-32G and TD-34 §6 specify `CK_CashDrawerTransactions_TransactionType_Code` with `TransactionType IN (1,2,3,4,5,6)` | `CK_CashDrawerTransactions_TransactionType_Code` |
| Branch `SuspendedSaleStatus` | `src/Branch/Branch.Domain/Pos/Sales/SuspendedSaleStatus.cs` | Branch `sales.SuspendedSales.SuspendedStatus`; Central has no authoritative suspended-cart write model | Suspended=1, Resumed=2, Cancelled=3 | TD-20, TD-32G and TD-34 §6 specify `CK_SuspendedSales_SuspendedStatus_Code` with `SuspendedStatus IN (1,2,3)` | `CK_SuspendedSales_SuspendedStatus_Code` |
| Branch `SalesInvoiceStatus` | `src/Branch/Branch.Domain/Pos/Sales/SalesInvoiceStatus.cs` | Branch `sales.SalesInvoices.InvoiceStatus`; Central immutable synchronized projection | Draft=1, Completed=2, Cancelled=3 | TD-20, TD-32G and TD-34 §6 specify `CK_SalesInvoices_InvoiceStatus_Code` with `InvoiceStatus IN (1,2,3)` | `CK_SalesInvoices_InvoiceStatus_Code` |
| Branch `SalesReturnStatus` | `src/Branch/Branch.Domain/Pos/Sales/SalesReturnStatus.cs` | Branch `sales.SalesReturns.ReturnStatus`; Central synchronized history | Requested=1, PendingInspection=2, Inspected=3, DispositionPending=4, Completed=5, Rejected=6 | TD-20, TD-32G and TD-34 §6 specify `CK_SalesReturns_ReturnStatus_Code` with `ReturnStatus IN (1,2,3,4,5,6)` | `CK_SalesReturns_ReturnStatus_Code` |
| Branch `PaymentTransactionStatus` | `src/Branch/Branch.Domain/Pos/Payments/PaymentTransactionStatus.cs` | Branch `payments.PaymentTransactions.TransactionStatus`; Central owns online transaction status and keeps synchronized POS history | Initiated=1, Pending=2, Confirmed=3, Failed=4, Cancelled=5 | TD-21, TD-32H and TD-34 §6 specify `CK_PaymentTransactions_TransactionStatus_Code` with `TransactionStatus IN (1,2,3,4,5)` | `CK_PaymentTransactions_TransactionStatus_Code` |
| Branch `PaymentSourceType` | `src/Branch/Branch.Domain/Pos/Payments/PaymentSourceType.cs` | Branch `payments.PaymentTransactions.SourceType`; Central payment transaction contract | Branch subset: PosInvoice=1. Central contract: POSInvoice=1, OnlineOrder=2 | TD-21 owns the complete Central catalogue. Branch enum intentionally remains a Branch-scoped subset; projection mapping must preserve the source contract | `CK_PaymentTransactions_SourceType_Code` |
| Branch `PaymentConfirmationSource` | `src/Branch/Branch.Domain/Pos/Payments/PaymentConfirmationSource.cs` | Branch `payments.PaymentTransactions.ConfirmationSource`; Central payment transaction contract | Branch subset: CashierRecorded=1. Central contract: CashierRecorded=1, CentralProviderVerified=2 | TD-21 owns the complete Central catalogue. Branch enum intentionally remains a Branch-scoped subset; projection mapping must preserve the source contract | `CK_PaymentTransactions_ConfirmationSource_Code` |

| Branch `SalePaymentAllocationStatus` | `src/Branch/Branch.Domain/Pos/Sales/SalePaymentAllocation.cs` | Branch `sales.SalePaymentAllocations.AllocationStatus`; Central financial-history projection | Pending=1, Confirmed=2, Failed=3, Reversed=4 | TD-20 / TD-32G specify the four-value catalogue | `CK_SalePaymentAllocations_AllocationStatus_Code` |
| Branch `InventoryQuarantineReason` | `src/Branch/Branch.Domain/Inventory/Quarantines/InventoryQuarantine.cs` | Branch `inventory.InventoryQuarantines.QuarantineReason`; Central projection | Damaged=1, Expired=2, NearExpiryHold=3, Other=4 | TD-18 / TD-32L specify the four-value catalogue; Other requires a description | `CK_InventoryQuarantines_QuarantineReason_Code` |
| Branch `InventoryQuarantineStatus` | `src/Branch/Branch.Domain/Inventory/Quarantines/InventoryQuarantine.cs` | Branch `inventory.InventoryQuarantines.QuarantineStatus`; Central projection | Active=1, ReleasedToSellable=2, DisposalRequested=3, Disposed=4 | TD-32L specifies the four-value lifecycle | `CK_InventoryQuarantines_QuarantineStatus_Code` |
| Branch `InventoryDisposalRequestStatus` | `src/Branch/Branch.Domain/Inventory/Quarantines/InventoryDisposalRequest.cs` | Branch-originated `inventory.InventoryDisposalRequests.RequestStatus`; Central synchronized copy | Submitted=1, UnderReview=2, Approved=3, Rejected=4 | TD-32L specifies the four-value request lifecycle | `CK_InventoryDisposalRequests_RequestStatus_Code` |

## 3. Ownership and projection safeguards

1. Central `ProductStatus` and `ProductUnitKind` are Central-owned. Branch catalogue projections must preserve the Central values; they do not create a new Branch enum authority.
2. Branch inventory enums are authoritative for physical stock execution. Central inventory copies are read-only projections and must preserve each source code and meaning exactly.
3. Branch POS/payment enums are bounded-context types. Central may store a wider source contract for online transactions; do not widen a Branch enum merely because the Central catalogue contains additional values.
4. Branch `PaymentSourceType.PosInvoice=1` maps to Central `PaymentTransactionSourceType.POSInvoice=1` only through an explicit projection mapping. Do not assume the C# member spelling establishes identity.
5. Branch `PaymentConfirmationSource.CashierRecorded=1` maps to Central `PaymentConfirmationSource.CashierRecorded=1`; CentralProviderVerified=2 is not a Branch POS event and must not be fabricated in Branch.
6. Central synchronized sales/inventory history is not a second write authority. Its SQL checks must accept only the relevant source contract and reject unknown codes before applying a projection.

## 4. Constraint naming and exact predicates

The names in Section 2 are the recommended deterministic names for DDL. The following exact predicates are required; nullable fields must retain their nullable semantics:

- Product status: `ProductStatus IN (1,2,3)`.
- Product branch availability status: `AvailabilityStatus IN (1,2)`.
- Product barcode type: `BarcodeType IN (1,2,3,4,5,6,7,8,9)`.
- Product media type: `MediaType IN (1)`.
- Product request status: `RequestStatus IN (1,2,3,4,5)` in both Branch-origin and Central-copy tables.
- Product request decision: `Decision IN (1,2,3)`.
- Product unit kind: `UnitKind IN (1,2,3,4,5)`.
- Warehouse location type: `LocationType IN (1,2,3,4)`.
- Inventory batch status: `BatchStatus IN (1,2,3,4,5)`.
- Inventory movement type: `MovementType IN (1,2,3,4,5,6,7,8,9,10,11,12)`.
- Reservation status: `ReservationStatus IN (1,2,3,4,5,6)`.
- Reservation release reason: `ReleaseReason IS NULL OR ReleaseReason IN (1,2,3,4)`.
- Cashier shift status: `ShiftStatus IN (1,2,3)`.
- Cash drawer transaction type: `TransactionType IN (1,2,3,4,5,6)`.
- Suspended sale status: `SuspendedStatus IN (1,2,3)`.
- Sales invoice status: `InvoiceStatus IN (1,2,3)`.
- Sales return status: `ReturnStatus IN (1,2,3,4,5,6)`.
- Payment transaction status: `TransactionStatus IN (1,2,3,4,5)`.
- Sale payment allocation status: `AllocationStatus IN (1,2,3,4)`.
- Inventory quarantine reason: `QuarantineReason IN (1,2,3,4)`.
- Inventory quarantine status: `QuarantineStatus IN (1,2,3,4)`.
- Inventory disposal request status: `RequestStatus IN (1,2,3,4)`.
- Central payment source type: `SourceType IN (1,2)`; Branch POS source subset: `SourceType IN (1)`.
- Central payment confirmation source: `ConfirmationSource IN (1,2)`; Branch POS source subset: `ConfirmationSource IN (1)`.

The nullable release reason CHECK must not require a reason for every reservation status. Application/state-transition validation must enforce when a release reason is required. Likewise, SQL allowlist CHECKs do not replace transition, actor, timestamp, or cross-row business validation.

## 5. Remaining code families without a Domain enum

Do not create enums mechanically for every tinyint or projection field. The registry includes Central-owned codes and integration/presentation codes that may not be consumed by a Domain aggregate. For each such family, record its owner and physical column in the next registry-manifest pass; add a Domain enum only when that bounded context has a use case that consumes the code as domain behavior.

Known remaining work includes:
- Central-owned supplier, procurement, pricing, online/CRM/fulfillment, payment/refund and operations/alert code families.
- Inventory stocktake, transfer, disposal, variance, alert and replenishment code families that are not represented by the current 19 Domain enum declarations. Quarantine reason/status and disposal-request status are represented by `InventoryQuarantineReason`, `InventoryQuarantineStatus` and `InventoryDisposalRequestStatus`.
- TD-15 device status/type projections, which are contracts but not currently represented by a Branch operational-device Domain enum.

## 6. Verification required before implementation closure

1. Add deterministic named CHECK constraints in the eventual Central/Branch DDL using Section 2/4 names and predicates.
2. Add SQL Server 2025 tests for each allowlisted value and at least one unknown value per code family. For nullable release reason, test NULL and each allowed value plus an invalid value.
3. Add explicit projection tests for inventory source-to-Central copies and the two bounded-context payment mappings.
4. Add a reflection-based test for the 19 current Domain enum declarations against the reviewed registry. Keep the two Branch payment subsets explicitly allowlisted as subsets rather than treating them as incomplete accidental enums.
5. Add a Branch SQL Server integration test project or approved shared harness. The current repository has Central SQL Server integration tests but no Branch SQL Server integration-test project.
6. Do not claim any constraint is deployed until SQL Server metadata tests query `sys.check_constraints` and verify the exact name, parent table and definition.
7. Do not begin BranchDbContext, EF configurations or migrations until the separate Branch physical-schema groups and final Central/Branch reconciliation are approved.

## 7. Non-Domain persisted code catalogue

Not every persisted code family is represented by a Domain enum. The Branch access snapshot stores a precomputed authorization result, so its closed numeric catalogue is tracked separately from the Central grant/revocation operation enum:

| Code family | Physical owner and column | Values | Required SQL CHECK | Semantics |
|---|---|---|---|---|
| BranchAccessSnapshotPermissionEffect | Branch `org.BranchAccessSnapshotPermissions.Effect` | Granted=1, Denied=2 | `CK_BranchAccessSnapshotPermissions_Effect_Code`: `Effect IN (1,2)` | Final effective permission result. Missing permission row in the active snapshot means denied by default. This is not Central `EmployeePermissionGrantEffect` (`Grant=1`, `Revoke=2`). |
| ProductBranchAvailabilityStatus | Central and Branch projection `catalog.ProductBranchAvailability.AvailabilityStatus` | Permitted=1, NotPermitted=2 | `CK_ProductBranchAvailability_AvailabilityStatus_Code`: `AvailabilityStatus IN (1,2)` | Central-owned availability result. |
| ProductBarcodeType | Central and Branch projection `catalog.ProductBarcodes.BarcodeType` | EAN13=1, EAN8=2, UPCA=3, UPCE=4, ITF14=5, Code128=6, GS1_128=7, QRCode=8, GS1DataMatrix=9 | `CK_ProductBarcodes_BarcodeType_Code`: `BarcodeType IN (1,2,3,4,5,6,7,8,9)` | Closed initial symbology catalogue; format-specific validation is defined in TD-32B §11.2. |
| ProductMediaType | Central and Branch projection `catalog.ProductMedia.MediaType` | Image=1 | `CK_ProductMedia_MediaType_Code`: `MediaType IN (1)` | Media category; MIME encoding is stored separately in ContentType. |
| ProductRequestStatus | Branch-origin and Central-copy `catalog.ProductRequests.RequestStatus` | Submitted=1, UnderReview=2, Approved=3, Rejected=4, ReturnedForCorrection=5 | `CK_ProductRequests_RequestStatus_Code`: `RequestStatus IN (1,2,3,4,5)` | Same local code contract on both copies; no cross-database FK. |
| ProductRequestDecision | Central `catalog.ProductRequestDecisions.Decision` | Approve=1, Reject=2, ReturnForCorrection=3 | `CK_ProductRequestDecisions_Decision_Code`: `Decision IN (1,2,3)` | Central decision authority. |

This is a physical code-family mapping, not an additional Domain enum declaration. Central computes the result from role permissions, employee grants/revocations, Branch assignment and applicable context; Branch applies the stored result together with current local device/session context.

## 8. Audit outcome

The current 19 Domain enums have been mapped to their owning physical columns and source specifications. The five Product Catalog code families without current Domain enum owners are separately recorded in Section 7 and TD-34 §22. This is a documentation-level parity baseline, not proof of implemented persistence. The next package must cover all remaining TD-34 code families, then implement and test the actual SQL/Domain/projection contracts after the existing schema approval gates are satisfied.
