# Phase 7 — Supplier Return and Maintenance SQL Server 2025 Contract Evidence

**Date:** 2026-12-13  
**PR:** #318 — Phase 7 consolidated Central/Branch schema reconciliation  
**Validated environment:** SQL Server 2025 (17.x), .NET 10

## CI result

| Suite | Result |
|---|---:|
| Physical schema SQL Server 2025 integration tests | **102/102 passed** |
| Architecture tests | **41/41 passed** |
| Central SQL integration tests | **2/2 passed** |
| Central Domain unit tests | **68/68 passed** |
| Branch Domain unit tests | **178/178 passed** |
| Total executed tests | **391/391 passed** |
| Build and test (.NET 10) | Passed |
| NuGet direct/transitive license audit | Passed |

## SupplierReturnLines — Branch and Central

`SupplierReturnRowLocalChecksContractTests` verifies positive and negative SQL execution for the row-local constraints in both database copies:

- `CK_SupplierReturnLines_ReturnQuantity_Positive`
- `CK_SupplierReturnLines_UnitCostSnapshot_NonNegative`
- `CK_SupplierReturnLines_ReturnReason_Code`
- `CK_SupplierReturnLines_ReturnReasonDetails_RequiredForOther`

The tests also verify that each CHECK constraint is enabled and trusted.

`CentralSupplierReturnBatchProvenanceFkTests` verifies the Branch and Central batch-provenance tuples:

- Branch FK: `(InventoryBatchId, PurchaseReceiptLineId, ProductId, ProductUnitId)` → Branch `InventoryBatches(InventoryBatchId, SourcePurchaseReceiptLineId, ProductId, ProductUnitId)`.
- Central FK: `(SourceBranchId, InventoryBatchId, PurchaseReceiptLineId, ProductId, ProductUnitId)` → Central `InventoryBatches(SourceBranchId, SourceRecordId, SourcePurchaseReceiptLineId, ProductId, ProductUnitId)`.
- Central referenced key is the unfiltered unique index `UX_InventoryBatches_SourceReceiptProvenance`; exact key-column order and FK `key_index_id` are asserted.
- Branch referenced key is `AK_InventoryBatches_Batch_Receipt_Product_Unit`; exact key-column order is asserted.
- Both FKs use NO ACTION; invalid batch/receipt/product/unit combinations are rejected; referenced batch deletion is blocked.
- ProductUnit relationships are local to each database. No cross-database FK is created.

## SupplierReturnSettlements — Central

The same test class verifies positive and negative execution for:

- `CK_SupplierReturnSettlements_CompensationMethod_Code`
- `CK_SupplierReturnSettlements_SettlementStatus_Code`
- `CK_SupplierReturnSettlements_SettlementAmount_ByMethod`
- `CK_SupplierReturnSettlements_Confirmed_RequiresEvidence`

The cases cover Refund, Replacement, CreditNote and AgreedPerCase amount behavior, invalid enum values, and the required supplier reference, settlement timestamp and confirming actor for a confirmed settlement. CHECK constraints are verified enabled and trusted.

## MaintenanceWorkLogs — Branch projection and Central record

- `BranchMaintenanceWorkLogProjectionContractTests` verifies the Branch-local request FK, NO ACTION delete behavior, complete confirmation-evidence CHECK, enabled/trusted metadata, filtered unique idempotency index and RowVersion type.
- The test verifies that the Branch confirmation projection has no FK to Central Employee/Identity tables; the employee GUID is a correlation validated by session/snapshot context.
- `OperationsMaintenanceIntegrityContractTests` verifies the corresponding Central confirmation CHECK is enabled/trusted and rejects partial confirmation evidence.

## Evidence boundary

These tests execute isolated SQL contract DDL against SQL Server 2025. They prove the tested relational constraints and catalog metadata only. They do **not** prove production DDL deployment, EF Core/Migrations parity, Branch-to-Central synchronization transactions, durable outbox replay, or application-level concurrency behavior. Those runtime gates remain in TD-52 and must be tested when Application/Worker implementations exist.

This evidence does not approve the complete Central or Branch physical schema packages and does not authorize EF Core, DbContexts or migrations.