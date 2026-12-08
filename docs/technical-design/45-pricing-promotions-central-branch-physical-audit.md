# TD-45 — Pricing, Promotions and Coupons Central/Branch Physical Audit (Batch 5)

**Date:** 2026-12-05  
**Baseline:** `master` after PR #243 merge (`25de888762416d000b88d355a95f0b6129d534fc`)  
**Scope:** TD-13 §3.5 Pricing/Promotions/Coupons inventory; TD-14 §6 relationships; TD-19 logical specifications; TD-32F physical, quota, code and delete-behavior supplements.  
**Status:** Inventory/source crosswalk and targeted integrity review completed; all five findings (F-45-01..05) carry recorded design dispositions (2026-12-05); SQL Server 2025 evidence remains pending. Not final schema approval.

## 1. Audit method and limits

This batch reconciles the Pricing/Promotions inventory against detailed logical and physical sources, with emphasis on Central authority, Branch atomic publication, Product/ProductUnit relationships, deterministic promotion rules, offline quota safety, redemption idempotency, polymorphic transaction references and local FK/delete behavior.

A physical design statement is not proof that SQL constraints have been deployed or tested. No SQL Server 2025 catalog/integration environment was available. No EF Core, DDL or migration is authorized by this audit.

## 2. TD-13 inventory-to-source crosswalk

All 12 Pricing/Promotions tables in TD-13 §3.5 have identifiable logical and physical source sections. The two quota tables are included in the later TD-13 inventory additions and are part of this 12-table count.

| # | Table | Logical source | Physical source |
|---:|---|---|---|
| 1 | `pricing.PriceVersions` | TD-19 §3.1 | TD-32F §§1, 2, 8, 12, 13 |
| 2 | `pricing.BranchPricingSnapshots` | TD-19 §3.3 | TD-32F §§1, 8, 13 |
| 3 | `pricing.ProductPrices` | TD-19 §3.2 | TD-32F §§2, 8, 13 |
| 4 | `pricing.PromotionVersions` | TD-19 §4.1 | TD-32F §§1, 8, 12, 13 |
| 5 | `pricing.Promotions` | TD-19 §4.2 | TD-32F §§3, 4, 5, 12, 13 |
| 6 | `pricing.PromotionConditions` | TD-19 §4.3 | TD-32F §§3, 12, 13 |
| 7 | `pricing.PromotionRewards` | TD-19 §4.4 | TD-32F §§4, 12, 13 |
| 8 | `pricing.Coupons` | TD-19 §5.1 | TD-32F §§5, 12, 13 |
| 9 | `pricing.PromotionRedemptions` | TD-19 §5.2 | TD-32F §§7, 8, 12, 13 |
| 10 | `pricing.CouponRedemptions` | TD-19 §5.3 | TD-32F §§7, 8, 12, 13 |
| 11 | `pricing.PromotionUsageQuotas` | TD-19 §5.4; TD-13 inventory addition | TD-32F §§6.1, 11, 12, 13 |
| 12 | `pricing.CouponUsageQuotas` | TD-19 §5.5; TD-13 inventory addition | TD-32F §§6.2, 11, 12, 13 |

**Crosswalk result:** 12/12 Pricing/Promotions inventory entries have identifiable logical and physical sources. This is source coverage, not final field-level approval or SQL Server execution evidence.

## 3. Reconciliations confirmed

1. **Central authority:** Central alone creates, edits, approves, suspends and publishes price/promotion/coupon definitions. Branch consumes read-only approved projections.
2. **Atomic publication:** Price, promotion and coupon data are one publication unit. Branch stages and validates the full payload/hash, applies it in one transaction, and activates BranchPricingSnapshots last. Failed publication must not advance the active version.
3. **Pricing:** Company-wide price is the default; a Branch exception exists only when explicitly approved. Published price rows are immutable; corrections create new versions. ProductPrices references the exact Product/ProductUnit selling tuple.
4. **Promotion rules:** Conditions, operators, rewards, precedence and stacking are closed/versioned and deterministic. A new condition/operator/reward requires a versioned code contract and compatibility review.
5. **Redemption history:** PromotionRedemptions is the general promotion-use event; CouponRedemptions is the coupon-specific event. A coupon must not be counted twice against a shared promotion cap. Retries use stable OperationId and payload identity.
6. **Offline quota safety:** Capped promotions/coupons cannot be redeemed offline without a valid Central-issued finite Branch quota. Per-customer caps require a known customer and customer-specific quota. Branch consumption and redemption event commit atomically.
7. **Quota reconciliation:** Branch cannot increase, transfer or extend quota locally. Unused quota is reclaimed/reallocated only by Central after Branch synchronization and acknowledgement. Quota rows remain retained after exhaustion/revocation.
8. **Delete behavior:** TD-32F §13 enumerates Central-local NO ACTION relationships and explicitly forbids cross-database FKs. Branch-local relationships are permitted only where the same parent is physically persisted in that Branch database.
9. **Code contracts:** TD-32F §12 assigns named CHECK constraints for persisted numeric code fields, including version statuses, promotion condition/operator/reward types, redemption types/statuses and quota statuses.

## 4. Findings requiring resolution

### F-45-01 — Branch-local Pricing/Promotion FK matrix is not enumerated

**Severity:** High — projection referential-integrity ambiguity.

TD-13 and TD-19 state that Branch persists approved projections for PriceVersions, ProductPrices, PromotionVersions, Promotions, PromotionConditions, PromotionRewards and quota tables; Coupons are projected where required for local validation. TD-19 §3.2 explicitly makes Product/ProductUnit FKs conditional on the Branch catalogue projection. TD-32F §13.2 says local FKs may exist only where the same parent is physically persisted, but does not enumerate the complete Branch-local dependent/parent key matrix.

**Disposition — design reconciled (2026-12-05):** TD-32F §13.2 now enumerates the Branch-local NO ACTION FK matrix. Price and promotion definitions, catalogue product/unit/category targets, coupons, redemptions and quota projections reference only matching local projection rows. A quota is usable only when its Promotion/Coupon definition is included in the same active Branch publication. `CustomerId`, `BranchId` and `IssuedByUserId` remain Central-owned correlations/actor provenance in Branch; transaction/customer typed source rules remain in F-45-03. `BranchPricingSnapshots` version numbers remain publication evidence, not FKs to Central version rows. TD-14 §6 records the quota relationships. No columns or tables were added and no cross-database FK is created.

SQL Server 2025 positive/negative FK and NO ACTION delete tests remain pending; this closes the design ambiguity only.

### F-45-02 — BranchPricingSnapshots “exactly one active” lifecycle exceeds the filtered unique guarantee

**Severity:** Medium — bootstrap/lifecycle ambiguity.

TD-32F §1 states that a Branch maintains exactly one active BranchPricingSnapshots row. TD-19 §3.3 and TD-32F §8 specify a filtered unique index allowing at most one active row. The index does not guarantee that an active row exists. The initial provisioning state before the first complete approved publication is not explicitly distinguished from steady state.

**Disposition — lifecycle resolved (2026-12-05):** zero active snapshots are permitted only before the first complete approved publication (bootstrap); price-dependent Branch operations are blocked until that publication succeeds. After bootstrap, exactly one active snapshot must exist at every committed operational state. Each later publication is serialized per Branch and atomically applies the complete projection, deactivates the prior snapshot, inserts the new active row last and commits. A failure preserves the prior active snapshot. The filtered unique index enforces at most one; the publication transaction protocol guarantees at least one after bootstrap. Recovery from an unexpected zero-active state requires taking the Branch out of price-dependent service and reapplying a complete approved publication. TD-19 §3.3, TD-32F §§1/9 are aligned. No new column or table is introduced.

SQL Server 2025 filtered-index, concurrent-activation, rollback and bootstrap tests remain pending; this is design-level lifecycle reconciliation only.

### F-45-03 — Redemption transaction/customer references need a complete typed relationship contract

**Severity:** High — audit and transaction-integrity ambiguity.

PromotionRedemptions and CouponRedemptions carry TransactionType (POSInvoice/OnlineOrder), TransactionId and optional TransactionLineId. CustomerId is also a Central customer GUID. TD-32F §13.2 explicitly leaves the exact Central customer/order key mapping and local actor/Branch references to final reconciliation and prohibits inferring a polymorphic TransactionId FK.

**Disposition — design reconciled (2026-12-05):** TD-19 §5.2–§5.3 and TD-32F §§8/13 now define a closed typed source map without schema-shape changes. `POSInvoice=1` resolves to Branch SalesInvoices/SalesInvoiceLines and the Central synchronized immutable invoice history; `OnlineOrder=2` resolves to Central Orders/OrderLines and is centrally originated. Optional promotion line IDs must belong to the exact source header. Central CustomerId has an optional local NO ACTION FK to crm.Customers; for OnlineOrder it is required and must equal Orders.CustomerId. Branch CustomerId is a Central GUID correlation checked against the invoice snapshot when present. BranchId is authenticated source context and must be populated from the sync envelope for POS in Central; for OnlineOrder it is required and must match the order's assigned Branch. CouponRedemptions must match their linked PromotionRedemptions on transaction type, transaction ID and customer, and the Coupon must belong to the same Promotion. TransactionType remains two separate TD-34 code catalogues for PromotionRedemption and CouponRedemption. Unique redemption indexes now include TransactionType. No generic polymorphic FK, new column or table is introduced.

SQL Server 2025 customer-FK, unique-index and transactional source-validation tests remain pending; this closes the design contract only.

### F-45-04 — Pricing row-local CHECK predicates need stable names

**Severity:** Medium — physical constraint traceability gap.

TD-19 describes row-local predicates without stable constraint names, while TD-32F §12 currently names the numeric code allowlists. Examples include:

- PriceVersions.VersionNumber > 0 and its effective date range.
- ProductPrices.UnitPrice >= 0 and its effective date range.
- PromotionVersions.VersionNumber > 0 and its effective date range.
- Promotions.Version > 0, effective date range and non-negative usage/benefit limits.
- PromotionConditions.ConditionGroup >= 0 and non-negative numeric thresholds.
- PromotionRewards numeric reward fields and MaximumDiscountAmount are non-negative; PromotionRedemptions.DiscountAmount is non-negative and optional AppliedQuantity is positive when supplied.
- Coupons.ValidToUtc > ValidFromUtc, MinimumOrderAmount is non-negative, and optional usage limits are positive.
- PromotionUsageQuotas/CouponUsageQuotas allocated/consumed bounds and valid date range.

**Disposition — design reconciled (2026-12-05):** TD-32F §14 now defines 22 deterministic `CK_{Table}_{Rule}` constraints with exact predicates for version/effective periods, non-negative prices and reward values, promotion limits/condition thresholds, redemption amounts/quantities, coupon limits and quota bounds/validity. The same predicates apply to each Central and approved Branch copy where the table is persisted. TD-36 and TD-37 now index all 22 exact source lines. Aggregate quota caps, cross-row effective-period overlap, reward/condition type compatibility and redemption/idempotency invariants remain Application/transaction rules, not row-local CHECKs. No columns or tables were added.

SQL Server 2025 positive/negative CHECK tests for all 22 constraints remain pending; this closes the naming/design gap only.

### F-45-05 — Central pricing actor columns lack an explicit FK/correlation policy

**Severity:** Medium — actor provenance and relationship-matrix ambiguity.

TD-19 defines CreatedByUserId and ApprovedByUserId on PriceVersions, ProductPrices, PromotionVersions, Promotions and Coupons. TD-32F §13.1 explicitly lists the auth.Users FK for quota IssuedByUserId, but does not enumerate the other pricing actor columns. TD-14 §6 also does not list these actor relationships. Their Central-local FK status is therefore not explicit, and Branch projections must not accidentally treat Central user IDs as Branch-local users.

**Disposition — actor policy reconciled (2026-12-05):** TD-32F §13.1 now lists Central-local NO ACTION FKs for every pricing actor column: PriceVersions, ProductPrices, PromotionVersions, Promotions, Coupons and both quota issuer columns. Required CreatedBy/IssuedBy actors and ProductPrices.ApprovedBy are non-null; optional ApprovedBy columns remain nullable until approval and reference auth.Users when populated. All populated pricing actors must be Central Employee accounts (`AccountType=Employee`) and pass the appropriate authorization check. System/Service actors are not permitted for pricing authoring/approval/issuance; TD-32A §14.4 allows them only in its two explicit revocation actor representations. Branch projections preserve the Central actor GUIDs as provenance only and create no local Branch auth.Users FK. TD-14 §6 and TD-19 §5.6 are aligned. No schema-shape change is introduced.

SQL Server 2025 positive/negative tests for required/nullable actor FKs, NO ACTION delete behavior and Employee-account authorization remain pending; this closes the design policy only.

## 5. Additional evidence gates

- SQL Server 2025 positive/negative tests for price/version/status/code checks, filtered unique indexes, local FKs and NO ACTION behavior.
- Atomic Branch publication tests for valid payload, invalid child row, stale version, same-version/same-hash replay and same-version/different-hash conflict.
- Concurrent quota issuance tests proving global/per-customer allocations never exceed configured caps.
- Concurrent Offline redemption tests proving quota decrement and redemption insertion are atomic and idempotent.
- Reconciliation tests proving a coupon redemption is not double-counted against its promotion and that quota reclaim waits for Branch acknowledgement.
- Verify exact Branch-local FK presence only where parent projections exist; no cross-database FK.
- Whole-package Central/Branch sign-off and runtime/security evidence remain open.

## 6. Batch disposition

- TD-13 Pricing/Promotions source crosswalk: **12/12 located**.
- Central publication and offline quota boundaries: **documented at source level; runtime proof pending**.
- F-45-01: **design reconciled; SQL Server 2025 local-FK/delete-behavior evidence pending**.
- F-45-02: **design reconciled; SQL Server 2025 bootstrap/activation/concurrency evidence pending**.
- F-45-03: **design reconciled; SQL Server 2025 FK/unique-index and source-validation evidence pending**.
- F-45-04: **design reconciled; SQL Server 2025 CHECK evidence pending**.
- F-45-05: **design reconciled; SQL Server 2025 actor-FK/delete-behavior and Employee-authorization evidence pending**.
- EF Core entities/configurations, DbContexts, DDL and migrations: **still blocked**.

Next audit batch should cover POS, sales, shifts, cash drawers, refunds and customer receipts using TD-13 §3.6, TD-14 §7, TD-20 and the applicable TD-32 physical supplements. Findings must be recorded before any physical mapping is changed.
