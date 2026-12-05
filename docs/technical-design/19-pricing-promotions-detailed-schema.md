# TD-19 — Detailed Logical Schema: Pricing, Promotions and Coupons

**Version:** 0.1  
**Status:** Approved by owner (2026-11-28)  
**Date:** 2026-11-07  
**Scope:** Central base prices by product/selling unit, branch-specific approved exceptions, version publication, product/basket promotions, promotion conditions/rewards, coupon definitions and redemption history.  
**Depends on:** Approved BRS Unit 05, PRC-01–PRC-12, PRM-01–PRM-03, CUP-01–CUP-03, GAP-13/GAP-14, TD-03, TD-04, TD-05, TD-13 and TD-14.

> This is a logical/physical table specification for review, not executable DDL, EF Core source code or a migration. Central alone manages prices/promotions/coupons. Branches consume approved versioned snapshots and record local use events where Offline operation permits.

## 1. Pricing invariants

1. Every PK is client-generated UUID v4 `Guid` / SQL Server `uniqueidentifier`; no integer identity PK.
2. Prices/discounts use `decimal`, not floating point. Internal monetary values remain `decimal(18,3)` and intermediate unit-price, discount and calculation steps retain full approved precision without display rounding. At the final invoice payable/display boundary only, JOD amounts are rounded to two decimals using .NET `MidpointRounding.AwayFromZero` semantics. Central and Branch use the same canonical rounding contract; component-level rounding is not performed unless separately required and approved (TD-31 §7).
3. All price and promotion effective instants use `datetime2(3)` UTC.
4. A price is defined per Product + ProductUnit. Each approved selling unit can have its own price.
5. The default base price is uniform across branches. A branch-specific exception is possible only when Central explicitly approves it.
6. A new approved version creates new effective-dated rows; it does not rewrite completed invoice/order snapshots.
7. Branches cannot create, modify, approve, extend or deactivate central pricing/promotions/coupons.
8. Offline branches use the latest successfully applied approved snapshot. An expired promotion is not applied; the approved base price remains the fallback.
9. Before sale completion, the POS recalculates any cart affected by a price/promotion validity change, displays the change and requires cashier confirmation.
10. The cashier cannot override a base price, promotion result or coupon eligibility.
11. Promotions do not stack by default. Explicitly stackable promotions require Central-approved compatibility settings and are evaluated deterministically by `Priority` descending, then stable `PromotionId` ascending. For non-stackable conflicts, the first eligible promotion in that order is selected. Product-level promotions are evaluated before basket-level promotions; coupons combine only where Central explicitly permits it; loyalty redemption is applied after discounts and remains Online-only. The same eligible quantity/value or discount identity must not be consumed twice (TD-31 §8; TD-32F §5).
12. Promotion conditions, validity, customer/order usage limits and maximum benefit quantity are evaluated centrally or against the last approved local rules as permitted.

## 2. Placement

| Table | Central DB | Each Branch DB |
|---|---|---|
| `pricing.PriceVersions` | Authoritative | Approved version projection |
| `pricing.ProductPrices` | Authoritative | Read-only approved price projection |
| `pricing.BranchPricingSnapshots` | No | Local applied-version/hash record |
| `pricing.PromotionVersions` | Authoritative | Approved version projection |
| `pricing.Promotions` | Authoritative | Read-only approved promotion projection |
| `pricing.PromotionConditions` | Authoritative | Read-only approved projection |
| `pricing.PromotionRewards` | Authoritative | Read-only approved projection |
| `pricing.Coupons` | Authoritative | Read-only approved projection where permitted |
| `pricing.PromotionUsageQuotas` | Central-issued finite quota authority | Read-only Branch quota projection; same quota GUID/source version/payload hash, no cross-database FK |
| `pricing.CouponUsageQuotas` | Central-issued finite quota authority | Read-only Branch quota projection; same quota GUID/source version/payload hash, no cross-database FK |
| `pricing.CouponRedemptions` | Central online authority and consolidated history | Durable local redemption event for permitted Offline POS use |
| `pricing.PromotionRedemptions` | Central online authority and consolidated history | Durable local promotion-usage event for POS Offline use |

A Branch redemption event and its Central synchronized copy share the same GUID. Branch quota projections preserve the Central quota GUID, source version and payload hash; there is no cross-database FK. Central reconciles usage after synchronization; an Offline branch must not silently invent a newer central usage state.

## 3. Base prices and publication versions

### 3.1 `pricing.PriceVersions` — Central; approved projection to Branch

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PriceVersionId | uniqueidentifier | No | PK; UUID v4 |
| VersionNumber | bigint | No | Monotonic Central publication version |
| VersionStatus | tinyint | No | Draft / Approved / Published / Superseded |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end |
| CreatedAtUtc | datetime2(3) | No | UTC |
| CreatedByUserId | uniqueidentifier | No | Central actor |
| ApprovedAtUtc | datetime2(3) | Yes | UTC |
| ApprovedByUserId | uniqueidentifier | Yes | Central approver |
| PublishedAtUtc | datetime2(3) | Yes | UTC |
| PayloadHash | binary(32) | Yes | SHA-256 of canonical publication payload |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Unique VersionNumber.
- Check VersionNumber > 0 and EffectiveToUtc is null or later than EffectiveFromUtc.
- Published versions are immutable; corrections create a new version.
- A Branch applies only a valid authenticated publication and records the applied version in BranchPricingSnapshots.

### 3.2 `pricing.ProductPrices` — Central; approved Branch projection

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ProductPriceId | uniqueidentifier | No | PK; UUID v4 |
| PriceVersionId | uniqueidentifier | No | FK → PriceVersions in Central; local FK to copied PriceVersions where projected |
| ProductId | uniqueidentifier | No | Central Product GUID; Branch local FK only if catalog projection exists |
| ProductUnitId | uniqueidentifier | No | Central ProductUnit GUID; Branch local FK only if catalog projection exists |
| BranchId | uniqueidentifier | Yes | Null = uniform company price; non-null = explicitly approved branch exception |
| CurrencyCode | char(3) | No | Currency code; JOD for current project |
| UnitPrice | decimal(18,3) | No | Price per selected selling unit |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end |
| IsActive | bit | No | Current row status |
| CreatedAtUtc | datetime2(3) | No | UTC |
| CreatedByUserId | uniqueidentifier | No | Central actor |
| ApprovedByUserId | uniqueidentifier | No | Central approver |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Check UnitPrice >= 0 and EffectiveToUtc is null or later than EffectiveFromUtc.
- FK to PriceVersions; Product/ProductUnit references are Central-local FKs.
- Use separate filtered unique indexes for company-wide rows (BranchId IS NULL) and branch exception rows (BranchId IS NOT NULL), scoped by PriceVersionId + ProductId + ProductUnitId + BranchId.
- Only Central may create a branch-specific exception. The default remains company-wide uniform pricing.
- A published price row is immutable. A later change creates a new row/version.
- A price is always associated with an active approved ProductUnit; unit prices are not stored in Catalog.ProductUnits.

### 3.3 `pricing.BranchPricingSnapshots` — Branch

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| BranchPricingSnapshotId | uniqueidentifier | No | PK; UUID v4 |
| PriceVersionNumber | bigint | No | Last successfully applied price version |
| PromotionVersionNumber | bigint | No | Last successfully applied promotion/coupon publication version |
| AppliedAtUtc | datetime2(3) | No | UTC |
| PayloadHash | binary(32) | No | SHA-256 of applied snapshot |
| IsActive | bit | No | At most one active snapshot |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Filtered unique index allowing at most one active snapshot row.
- Zero active rows are permitted only before the first successful complete publication (bootstrap). Until then, price-dependent Branch operations are blocked; no default or stale price fallback is allowed.
- After first activation, exactly one active snapshot must exist at every committed operational state. Each later publication is serialized per Branch and atomically applies the full validated projection, deactivates the previous snapshot, inserts the new active snapshot last and commits. Failure rolls back to the prior active snapshot; no committed zero-active interval is permitted.
- A restored/provisioned Branch that unexpectedly has no active snapshot is taken out of price-dependent service until an approved full publication is reapplied.
- Branch cannot change version numbers, extend validity or create a local override.

## 4. Promotion publication and promotions

### 4.1 `pricing.PromotionVersions` — Central; approved projection to Branch

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PromotionVersionId | uniqueidentifier | No | PK; UUID v4 |
| VersionNumber | bigint | No | Monotonic Central publication version |
| VersionStatus | tinyint | No | Draft / Approved / Published / Superseded |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end |
| CreatedAtUtc | datetime2(3) | No | UTC |
| CreatedByUserId | uniqueidentifier | No | Central actor |
| ApprovedAtUtc | datetime2(3) | Yes | UTC |
| ApprovedByUserId | uniqueidentifier | Yes | Central approver |
| PublishedAtUtc | datetime2(3) | Yes | UTC |
| PayloadHash | binary(32) | Yes | SHA-256 of canonical promotion/coupon publication |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Unique VersionNumber; VersionNumber > 0.
- Check `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc`.
- Published versions are immutable; corrections create a new publication version.
- A Branch advances PromotionVersionNumber only after the complete promotion/coupon snapshot is validated and durably applied.

### 4.2 `pricing.Promotions` — Central; approved Branch projection

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PromotionId | uniqueidentifier | No | PK; UUID v4 |
| PromotionVersionId | uniqueidentifier | No | FK → PromotionVersions |
| PromotionCode | nvarchar(60) | No | Stable promotion code |
| Version | int | No | Positive version per PromotionCode |
| Name | nvarchar(160) | No | Display name |
| Description | nvarchar(1000) | Yes | Optional description |
| PromotionScope | tinyint | No | ProductLevel / BasketLevel |
| PromotionStatus | tinyint | No | Draft / Approved / Scheduled / Active / Expired / Deactivated |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | No | UTC end; required for scheduled promotion |
| CombinationMode | tinyint | No | ExclusiveBest / ExplicitStack |
| CanCombineWithProductPromotions | bit | No | Explicit Central setting |
| CanCombineWithBasketPromotions | bit | No | Explicit Central setting |
| CanCombineWithCoupons | bit | No | Explicit Central setting |
| MaxBenefitQuantityPerOrder | decimal(18,3) | Yes | Optional benefit cap |
| MaxBenefitQuantityPerCustomer | decimal(18,3) | Yes | Optional benefit cap |
| MaxUsesPerCustomer | int | Yes | Optional use limit |
| Priority | int | No | Promotion precedence: descending Priority, then ascending stable PromotionId |
| CreatedAtUtc | datetime2(3) | No | UTC |
| CreatedByUserId | uniqueidentifier | No | Central creator |
| ApprovedAtUtc | datetime2(3) | Yes | UTC |
| ApprovedByUserId | uniqueidentifier | Yes | Central approver |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- FK PromotionVersionId → PromotionVersions; restrict delete.
- Unique PromotionCode + Version.
- Check Version > 0; EffectiveToUtc > EffectiveFromUtc; maximum limits are null or non-negative.
- Published/active versions are immutable; modifications create a new version.
- Product-level and basket-level scope is explicit.
- Combination flags are set by Central; absence of an explicit allow means no stacking.
- The engine evaluates product-level promotions before basket-level promotions. Eligible promotions follow deterministic precedence (`Priority` descending, then stable `PromotionId` ascending); stacking is disabled by default and requires explicit Central-approved compatibility settings. Coupons combine only where Central explicitly permits it.
- The same promotion/discount identity cannot be applied twice to the same transaction line.

### 4.3 `pricing.PromotionConditions` — Central; approved Branch projection

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PromotionConditionId | uniqueidentifier | No | PK; UUID v4 |
| PromotionId | uniqueidentifier | No | FK → Promotions |
| ConditionGroup | int | No | Groups conditions for AND/OR evaluation |
| LogicalOperator | tinyint | No | AND / OR within approved condition group |
| ConditionType | tinyint | No | Stable condition type code |
| Operator | tinyint | No | Equals / In / GreaterThan / GreaterOrEqual / LessThan / Between etc. as supported |
| ProductId | uniqueidentifier | Yes | Optional Product scope |
| ProductCategoryId | uniqueidentifier | Yes | Optional Category scope |
| MinimumQuantity | decimal(18,3) | Yes | Optional quantity threshold |
| MinimumOrderAmount | decimal(18,3) | Yes | Optional basket amount threshold |
| ValueText | nvarchar(500) | Yes | Optional typed comparison value |
| ValueNumber | decimal(18,3) | Yes | Optional typed comparison value |
| IsActive | bit | No | Part of the promotion version |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- FK Promotion; restrict delete.
- Check ConditionGroup >= 0 and numeric thresholds are non-negative where used.
- A condition row populates only the value fields required by its ConditionType; validate in application/domain logic.
- Product/category references are local FKs in Central; Branch projection uses local catalog IDs only where present.
- The closed, versioned catalogues are: ConditionType `ProductMatch=1`, `CategoryMatch=2`, `MinimumQuantity=3`, `MinimumBasketAmount=4`; Operator `Equals=1`, `In=2`, `GreaterThan=3`, `GreaterOrEqual=4`, `LessThan=5`, `LessOrEqual=6`, `Between=7`; RewardType `PercentageDiscount=1`, `FixedMonetaryDiscount=2`, `FixedUnitPrice=3`, `FreeBonusQuantity=4`. Each ConditionType has a narrower valid Operator set enforced by Application/Domain validation. These assignments are governed by TD-32F and TD-34.

### 4.4 `pricing.PromotionRewards` — Central; approved Branch projection

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PromotionRewardId | uniqueidentifier | No | PK; UUID v4 |
| PromotionId | uniqueidentifier | No | FK → Promotions |
| RewardType | tinyint | No | Stable reward type code |
| TargetProductId | uniqueidentifier | Yes | Optional target Product |
| TargetProductUnitId | uniqueidentifier | Yes | Optional target selling unit |
| DiscountPercent | decimal(9,4) | Yes | Percentage reward where applicable |
| DiscountAmount | decimal(18,3) | Yes | Fixed monetary reward where applicable |
| FixedUnitPrice | decimal(18,3) | Yes | Fixed-price reward where applicable |
| RewardQuantity | decimal(18,3) | Yes | Free/bonus quantity where applicable |
| MaximumDiscountAmount | decimal(18,3) | Yes | Optional cap |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- FK Promotion; restrict delete.
- Numeric reward values are non-negative and validated against RewardType; exactly the required value fields are populated.
- Target product/unit must be consistent where both are supplied.
- Reward types and rounding behavior are stable application contracts; no arbitrary code execution or expression text is stored in the database.

## 5. Coupons and redemption records

### 5.1 `pricing.Coupons` — Central; approved Branch projection where permitted

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CouponId | uniqueidentifier | No | PK; UUID v4 |
| PromotionId | uniqueidentifier | No | FK → Promotions |
| CouponCode | nvarchar(80) | No | Unique normalized code |
| CouponStatus | tinyint | No | Draft / Active / Suspended / Expired |
| ValidFromUtc | datetime2(3) | No | UTC |
| ValidToUtc | datetime2(3) | No | UTC end |
| MinimumOrderAmount | decimal(18,3) | Yes | Optional minimum basket amount |
| MaximumTotalUses | int | Yes | Optional global use limit |
| MaximumUsesPerCustomer | int | Yes | Optional per-customer limit |
| CreatedAtUtc | datetime2(3) | No | UTC |
| CreatedByUserId | uniqueidentifier | No | Central actor |
| ApprovedByUserId | uniqueidentifier | Yes | Central approver |
| ApprovedAtUtc | datetime2(3) | Yes | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Unique normalized CouponCode.
- Coupon must reference a valid Promotion version and cannot extend beyond its promotion validity unless the approved rules explicitly allow it.
- Check ValidToUtc > ValidFromUtc; usage limits are null or positive.
- Central alone issues, edits, suspends and publishes coupons.
- Coupon validation checks validity, eligibility, minimum order and usage limits before application.

### 5.2 `pricing.PromotionRedemptions` — Branch durable event; Central authority/consolidated history

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PromotionRedemptionId | uniqueidentifier | No | PK; generated at transaction origin and preserved centrally |
| PromotionId | uniqueidentifier | No | Promotion version GUID |
| CustomerId | uniqueidentifier | Yes | Customer GUID where known |
| TransactionType | tinyint | No | POSInvoice / OnlineOrder |
| TransactionId | uniqueidentifier | No | Invoice or Order GUID; logical reference |
| TransactionLineId | uniqueidentifier | Yes | Line GUID when promotion is line-specific |
| BranchId | uniqueidentifier | Yes | Branch origin for POS redemption |
| AppliedQuantity | decimal(18,3) | Yes | Quantity counted against promotion cap |
| DiscountAmount | decimal(18,3) | No | Actual discount applied |
| AppliedAtUtc | datetime2(3) | No | UTC |
| OperationId | uniqueidentifier | No | Idempotency key |
| RowVersion | rowversion | No | Concurrency token |

### 5.3 `pricing.CouponRedemptions` — Branch durable event; Central authority/consolidated history

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CouponRedemptionId | uniqueidentifier | No | PK; generated at origin and preserved centrally |
| CouponId | uniqueidentifier | No | Coupon GUID |
| PromotionRedemptionId | uniqueidentifier | No | FK to local PromotionRedemptions copy where colocated; logical GUID otherwise |
| CustomerId | uniqueidentifier | Yes | Customer GUID |
| TransactionType | tinyint | No | POSInvoice / OnlineOrder |
| TransactionId | uniqueidentifier | No | Invoice or Order GUID |
| BranchId | uniqueidentifier | Yes | Branch origin for POS |
| RedeemedAtUtc | datetime2(3) | No | UTC |
| RedemptionStatus | tinyint | No | Applied / Reversed / Rejected |
| OperationId | uniqueidentifier | No | Idempotency key |
| RowVersion | rowversion | No | Concurrency token |

**Typed transaction source contract — applies to both redemption tables**

- `TransactionType=POSInvoice` (code 1 in the separate Promotion/Coupon redemption type catalogues): `TransactionId` identifies `sales.SalesInvoices.SalesInvoiceId`. For `PromotionRedemptions`, a non-null `TransactionLineId` identifies `sales.SalesInvoiceLines.SalesInvoiceLineId` and must belong to that exact invoice. The Branch invoice is authoritative; Central validates the synchronized immutable invoice/header-line copy before accepting the event.
- `TransactionType=OnlineOrder` (code 2 in the separate Promotion/Coupon redemption type catalogues): `TransactionId` identifies `online.Orders.OrderId`. For `PromotionRedemptions`, a non-null `TransactionLineId` identifies `online.OrderLines.OrderLineId` and must belong to that exact order. Online orders and online redemptions originate in Central; Branch assigned-order projections do not originate or independently reapply an OnlineOrder redemption.
- `CouponRedemptions` uses the same TransactionType-to-header mapping but has no TransactionLineId. The Promotion and Coupon redemption type catalogues remain separate stable code contracts; do not merge or renumber them.
- `CustomerId` is nullable for POSInvoice and, when supplied, must equal the invoice's CustomerId. It is required for OnlineOrder and must equal `online.Orders.CustomerId`. Central enforces an optional local FK from each redemption CustomerId to `crm.Customers.CustomerId`; Branch keeps CustomerId as a Central-owned GUID correlation and validates it against the local invoice snapshot when present. No Branch CRM FK is introduced.
- `BranchId` on POS-originated rows is trusted source context: the Branch source obtains identity from its local database/operation context, and the Central synchronized copy must populate it from the authenticated Branch sync envelope. For OnlineOrder, BranchId is required on the Central redemption and must equal `online.Orders.BranchId`. It is not a cross-database FK.
- A `CouponRedemptions` row must reference a `PromotionRedemptions` row for the same TransactionType and TransactionId and the same CustomerId; its Coupon must belong to the same Promotion as that linked promotion redemption. Validate this tuple atomically; the existing PromotionRedemptionId FK alone does not prove these matching values.
- Validate the closed TransactionType map, exact source header, optional same-header line, CustomerId and Branch context atomically with redemption insertion. Reject unknown TransactionType values, missing source rows, mismatched lines/customers/branches and unsupported source combinations. `TransactionId` and `TransactionLineId` remain typed GUID correlations, not generic SQL FKs to unrelated tables.

**Constraints and indexes**
- Promotion → PromotionConditions, PromotionRewards, PromotionRedemptions and PromotionUsageQuotas is 1:N.
- Coupon → CouponRedemptions and CouponUsageQuotas is 1:N.
- Promotion → PromotionRedemptions is 1:N.
- Unique OperationId per processing scope and unique promotion/transaction/line combination prevent duplicate use.
- Coupon code + transaction is unique; repeated checkout/POS retries return the original redemption result.
- CouponRedemptions is the coupon-specific usage record; PromotionRedemptions is the general promotion usage record. Do not count a coupon twice when enforcing a shared promotion limit.
- Online redemption is centrally validated. Branch Offline redemption is durably recorded locally and synchronized idempotently.
- Central issues finite Branch-specific quotas so the sum of issued quotas cannot exceed configured global/customer caps. A capped promotion or coupon cannot be redeemed Offline without a valid matching quota; customer-specific limits require a customer-specific quota and a known customer, otherwise the capped redemption is rejected.
- Branch quota consumption and its local redemption event commit atomically. Duplicate OperationId/redemption retries return the original outcome. Unused quota is reclaimed/reallocated only through a Central command after the Branch has synchronized and acknowledged its quota state (TD-32F §6).


### 5.4 `pricing.PromotionUsageQuotas` — Central authority; read-only Branch projection

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PromotionUsageQuotaId | uniqueidentifier | No | PK; Guid |
| PromotionId | uniqueidentifier | No | Central FK → Promotions |
| BranchId | uniqueidentifier | No | Central FK → org.Branches |
| CustomerId | uniqueidentifier | Yes | Central FK → crm.Customers; NULL means Branch-wide quota |
| AllocatedUses | int | No | Default 0; non-negative |
| ConsumedUses | int | No | Default 0; between 0 and AllocatedUses |
| AllocatedQuantity | decimal(18,3) | No | Default 0; non-negative; used only when the approved promotion cap includes benefit quantity |
| ConsumedQuantity | decimal(18,3) | No | Default 0; between 0 and AllocatedQuantity |
| ValidFromUtc | datetime2(3) | No | UTC |
| ValidToUtc | datetime2(3) | No | UTC; strictly later than ValidFromUtc |
| QuotaStatus | tinyint | No | Pending=1, Active=2, Exhausted=3, Revoked=4, Expired=5 |
| IssuedAtUtc | datetime2(3) | No | UTC |
| IssuedByUserId | uniqueidentifier | No | Central actor FK → auth.Users |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- CHECK AllocatedUses >= 0 and ConsumedUses BETWEEN 0 AND AllocatedUses; analogous non-negative/bounded checks for AllocatedQuantity and ConsumedQuantity.
- CHECK ValidToUtc > ValidFromUtc and QuotaStatus IN (1,2,3,4,5).
- Unique branch-wide scope index on (PromotionId, BranchId, ValidFromUtc) WHERE CustomerId IS NULL; unique customer scope index on (PromotionId, BranchId, CustomerId, ValidFromUtc) WHERE CustomerId IS NOT NULL. These indexes apply regardless of QuotaStatus; a new quota after revocation/exhaustion uses a new ValidFromUtc.
- Index (BranchId, QuotaStatus, ValidToUtc).
- Central aggregate issuance is transactionally capped by the promotion's configured global/per-customer limits. A Branch projection preserves the quota GUID/source version/payload hash and has no cross-database FK.

### 5.5 `pricing.CouponUsageQuotas` — Central authority; read-only Branch projection

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CouponUsageQuotaId | uniqueidentifier | No | PK; Guid |
| CouponId | uniqueidentifier | No | Central FK → Coupons |
| BranchId | uniqueidentifier | No | Central FK → org.Branches |
| CustomerId | uniqueidentifier | Yes | Central FK → crm.Customers; NULL means Branch-wide quota |
| AllocatedUses | int | No | Default 0; non-negative |
| ConsumedUses | int | No | Default 0; between 0 and AllocatedUses |
| ValidFromUtc | datetime2(3) | No | UTC |
| ValidToUtc | datetime2(3) | No | UTC; strictly later than ValidFromUtc |
| QuotaStatus | tinyint | No | Pending=1, Active=2, Exhausted=3, Revoked=4, Expired=5 |
| IssuedAtUtc | datetime2(3) | No | UTC |
| IssuedByUserId | uniqueidentifier | No | Central actor FK → auth.Users |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- CHECK AllocatedUses >= 0 and ConsumedUses BETWEEN 0 AND AllocatedUses.
- CHECK ValidToUtc > ValidFromUtc and QuotaStatus IN (1,2,3,4,5).
- Unique branch-wide scope index on (CouponId, BranchId, ValidFromUtc) WHERE CustomerId IS NULL; unique customer scope index on (CouponId, BranchId, CustomerId, ValidFromUtc) WHERE CustomerId IS NOT NULL. These indexes apply regardless of QuotaStatus; a new quota after revocation/exhaustion uses a new ValidFromUtc.
- Index (BranchId, QuotaStatus, ValidToUtc).
- Central allocation never exceeds MaximumTotalUses or the applicable MaximumUsesPerCustomer. A Branch projection preserves the quota GUID/source version/payload hash and has no cross-database FK.

## 5.6 Central actor provenance and identity contract

| Table | Central actor columns | Nullability |
|---|---|---|
| `pricing.PriceVersions` | CreatedByUserId; ApprovedByUserId | CreatedBy required; ApprovedBy nullable until approval |
| `pricing.ProductPrices` | CreatedByUserId; ApprovedByUserId | Both required |
| `pricing.PromotionVersions` | CreatedByUserId; ApprovedByUserId | CreatedBy required; ApprovedBy nullable until approval |
| `pricing.Promotions` | CreatedByUserId; ApprovedByUserId | CreatedBy required; ApprovedBy nullable until approval |
| `pricing.Coupons` | CreatedByUserId; ApprovedByUserId | CreatedBy required; ApprovedBy nullable until approval |
| `pricing.PromotionUsageQuotas` | IssuedByUserId | Required |
| `pricing.CouponUsageQuotas` | IssuedByUserId | Required |

Every populated actor column has a Central-local NO ACTION FK to `auth.Users(UserId)`. Pricing authoring/approval/issuance actors must be actual Central Employee accounts (`auth.Users.AccountType=Employee`), and the Application Layer must also enforce the relevant role/permission and approval workflow. A required actor is never null; an optional ApprovedByUserId is null before approval and must be a real Employee user when populated. These columns do not permit System/Service actors: TD-32A §14.4 reserves that representation for the two explicit nullable revocation actor contracts only. Do not fabricate a UserId for a worker/service.

Branch projections preserve the original Central actor GUIDs as provenance only. Branch has no local FK for these Central actor IDs and must not resolve them against Branch employee/session identities or substitute a different Branch user. No cross-database FK is created.

## 6. Calculation and snapshot boundaries

- Product price lookup resolves the active Product + ProductUnit price, applying a branch-specific exception only if Central has explicitly published one; otherwise use the uniform company-wide price.
- The calculation engine evaluates only the latest valid local publication in Branch Offline mode.
- Product-level promotions are evaluated before basket-level promotions. Promotions do not stack by default; eligible promotions use deterministic precedence (`Priority` descending, then `PromotionId` ascending), with explicit Central-approved compatibility required for stacking.
- Basket-level promotions and coupons do not combine automatically; explicit Central combination settings are required.
- Loyalty points are applied after discounts under the approved loyalty rules.
- Promotion and coupon usage is recorded once per transaction/line and is idempotent.
- POS invoice lines and online order lines retain snapshots of base unit price, applied promotion/coupon identifiers and versions, discount amounts, final unit/line values and calculation context. A later price/promotion change never recalculates a completed historical transaction.
- If an open POS cart's price/promotion expires or changes, the cart is recalculated and the cashier must confirm the displayed change before payment.
- Internal monetary values remain `decimal(18,3)` with no premature intermediate/component rounding. The final JOD invoice payable/display amount is rounded to two decimals using .NET `MidpointRounding.AwayFromZero` semantics; Central and Branch share the canonical rule (TD-31 §7).

## 7. Requirement traceability

| Approved requirement/decision | Schema support |
|---|---|
| PRC-01–PRC-04 | Central PriceVersions/ProductPrices; immutable version history and actor/effective period |
| PRC-05–PRC-07 | Promotions, conditions, rewards, Coupons and redemption records |
| PRC-08–PRC-10 / GAP-14 | BranchPricingSnapshots and versioned local projections; expiry/base-price fallback and historical snapshots |
| PRC-11 | Decimal precision and JOD final rounding policy |
| PRC-12 | Effective dates, cart reprice and confirmation; application workflow over price versions |
| PRM-01–PRM-03 / GAP-13 | Combination flags, deterministic precedence, explicit stacking, benefit caps, product-first and basket/coupon ordering |
| CUP-01–CUP-03 | Centrally issued Coupons with validity, minimum order and usage limits |
| UNT-02 | ProductPrices keyed by ProductUnitId |

## 8. Remaining review risks

1. Define promotion/coupon usage retention and archival duration through the legally validated retention/privacy matrix, and confirm the authoritative customer-identity source for Offline redemption workflows. These are evidence/policy gates; they do not reopen the approved quota-allocation, promotion-precedence, catalogue or rounding contracts.

## 9. Approval boundary and next step

TD-19 specifies Pricing & Promotions only. It does not create SQL tables, EF Core entities, DDL or migrations. The next detailed group is POS, Sales, Invoices, Returns and Exchanges, followed by Payments, Online/CRM/Fulfillment, Operations, Alerts, Audit and Reporting.

**No SQL table, EF Core entity, DDL or migration is created by this document.**
