# TD-32F — Central Pricing, Promotions and Offline Usage Physical Schema Decisions

**Version:** 0.1  
**Status:** Delegated design approval — approved for physical mapping.  
**Date:** 2026-11-28  
**Depends on:** TD-19, TD-26, TD-30, TD-31 and TD-32.

## 1. Authority and publication model

- Central is the sole authority for base prices, branch-specific exceptions, promotions, coupons, approval, publication and global usage allocation.
- Branches consume read-only approved versioned snapshots. Branch users cannot create, edit, approve, extend or deactivate Central pricing/promotion/coupon definitions.
- Price and promotion/coupon data are one atomic publication unit. A Branch stages and validates the complete catalog/price/promotion/coupon payload and hash, then applies all changes in one Branch transaction and activates the new `BranchPricingSnapshots` row last. Any failure rolls back the whole apply; the active version does not advance partially.
- **Bootstrap lifecycle:** before the first complete approved publication has been successfully applied, zero `BranchPricingSnapshots` rows and therefore zero active rows are permitted. While no active snapshot exists, the Branch is not pricing-ready: POS sale completion and any other price-dependent Branch operation must be rejected with a stable not-ready outcome; no default, stale or locally invented price may be used.
- **Steady-state lifecycle:** after the first successful activation, exactly one active `BranchPricingSnapshots` row must exist at every committed operational state. Every later publication is serialized per Branch (transaction-owned application lock or equivalent). In one transaction, apply and validate the complete new projection, deactivate the prior snapshot, insert the new active snapshot last, and commit. No intermediate zero-active state is visible outside the transaction. A failed apply rolls back and preserves the previous active snapshot. The filtered unique index enforces at most one; this transaction protocol establishes at least one after bootstrap.
- If recovery/restore leaves an already-provisioned Branch without an active snapshot, keep price-dependent operations disabled until a complete approved publication is reapplied; this is a maintenance recovery state, not a permitted normal lifecycle.
- A Branch maintains exactly one active `BranchPricingSnapshots` row after bootstrap. It records both PriceVersionNumber and PromotionVersionNumber plus the combined canonical payload hash.
- On reconnect, Central publication and Branch apply are idempotent by publication/version and payload hash.

## 2. Base pricing

1. Price is defined per Product + ProductUnit. Every sellable unit has its own active price.
2. Company-wide price is the default. A branch-specific exception exists only when explicitly approved by Central and published in the same versioned snapshot.
3. Price rows are immutable once published. Corrections create a new price version and new effective-dated rows.
4. Branch Offline uses the latest successfully applied approved base-price snapshot as its fallback; Branch never invents or locally edits a price.
5. A price change/expiry affecting an open POS cart forces recalculation and cashier confirmation before payment.
6. JOD is the only enabled selling currency in the first release; prices remain decimal(18,3), and the final invoice rounding boundary follows TD-31 AwayFromZero to two decimals.

## 3. Promotion condition catalogue

Only the following versioned application condition types are supported initially:

| ConditionType | Meaning | Required data |
|---|---|---|
| 1 | Product match | ProductId |
| 2 | Category match | ProductCategoryId |
| 3 | Minimum quantity | MinimumQuantity |
| 4 | Minimum basket amount | MinimumOrderAmount |

Allowed operators are Equals=1, In=2, GreaterThan=3, GreaterOrEqual=4, LessThan=5, LessOrEqual=6 and Between=7, but each ConditionType has a narrower valid operator set enforced by the application contract. Numeric conditions use decimal(18,3). ValueText/ValueNumber are populated only where required by the type.

ConditionGroup semantics:
- Rows in one ConditionGroup use one consistent LogicalOperator (AND=1 or OR=2).
- Conditions within the group are evaluated using that operator.
- Different groups are combined using AND.
- A mixed LogicalOperator within one group is invalid.
- Product and category references must belong to the same published product catalogue version as the promotion.

No arbitrary SQL, C#, script, expression tree, or executable JSON expression is stored or evaluated.

## 4. Promotion reward catalogue

Only the following versioned reward types are supported initially:

| RewardType | Meaning | Required fields |
|---|---|---|
| 1 | Percentage discount | DiscountPercent |
| 2 | Fixed monetary discount | DiscountAmount |
| 3 | Fixed unit price | FixedUnitPrice |
| 4 | Free/bonus quantity | RewardQuantity and target Product/Unit where the bonus is a separate product |

- Exactly the fields required by RewardType are populated; irrelevant reward columns remain null.
- Numeric reward values and maximum discount are non-negative.
- Product/unit target consistency is validated.
- Product-level and basket-level scopes remain explicit. No reward can be applied twice to the same eligible quantity/value unless the approved stacking configuration explicitly permits it.
- Adding a new condition/operator/reward type requires a versioned code contract, tests and a reviewed schema compatibility change.

## 5. Deterministic promotion precedence and stacking

- Promotions do not stack by default.
- An explicitly stackable promotion must have Central-approved compatibility flags for product, basket and coupon combination.
- Eligible promotions are evaluated in deterministic order: configured Priority descending, then PromotionId ascending.
- For non-stackable conflicts, the first eligible promotion in that order is selected. For stackable promotions, the engine applies eligible promotions in that order only while compatibility and non-double-consumption rules remain satisfied.
- Product-level promotions are evaluated before basket-level promotions. Coupons combine only where explicit Central configuration permits. Loyalty redemption is applied after discounts and remains Online-only.
- The same promotion/coupon identity cannot be applied twice to the same transaction line.
- Completed invoice/order snapshots retain the promotion IDs/versions, base price, reward details, calculation context and discount amounts. Later edits never rewrite history.

## 6. Offline promotion and coupon usage

1. Branch may apply only a complete Central-approved snapshot that is within its configured validity period. An expired promotion is not applied; the approved base price remains the fallback.
2. Branch never creates or extends a promotion/coupon snapshot locally.
3. A promotion/coupon with a cross-Branch global or per-customer usage limit cannot be redeemed Offline unless Central has issued a finite Branch-specific quota that guarantees the cap.
4. A promotion with `MaxUsesPerCustomer` or `MaxBenefitQuantityPerCustomer` requires a customer-specific quota for Offline use. If the customer is unknown or no valid quota exists, reject that capped Offline promotion.
5. A coupon with `MaximumTotalUses` or `MaximumUsesPerCustomer` requires a Branch quota; a per-customer limit requires a customer-specific quota. Without it, reject Offline redemption.
6. Uncapped promotions/coupons may be used Offline against the approved snapshot, subject to ordinary validity and local transaction constraints.
7. Quota consumption and the local redemption event are committed atomically in the Branch database. Duplicate OperationId/redemption retries return the original outcome.
8. Central allocates quota transactionally so the sum of issued Branch quotas never exceeds the global promotion/coupon cap. Reconciliation does not retroactively invalidate a valid quota-backed redemption.
9. Branches cannot transfer, increase or extend quota locally. Unused quota can be reclaimed/reallocated only by a Central command after the Branch has synchronized and acknowledged the quota state.

### 6.1 New Central table `pricing.PromotionUsageQuotas`

Stores Central-issued finite usage/quantity quota per Branch, optionally scoped to a customer.

Required fields:
- PromotionUsageQuotaId (Guid PK), PromotionId, BranchId, nullable CustomerId, AllocatedUses, ConsumedUses, AllocatedQuantity, ConsumedQuantity, ValidFromUtc, ValidToUtc, QuotaStatus, IssuedAtUtc, IssuedByUserId, RowVersion.
- Central FK to Promotion and Branch; optional Customer FK.
- A Branch-local projection uses the same quota ID and Central source identifiers but no cross-database FK.
- Allocated/consumed counters are non-negative; consumed cannot exceed allocated.
- Unique quota scope per Promotion + Branch + nullable Customer + ValidFromUtc using separate filtered indexes for branch-wide and customer-scoped rows. Uniqueness applies regardless of QuotaStatus; a new quota after revocation/exhaustion uses a new ValidFromUtc.
- Central aggregate issuance is transactionally capped by the promotion's configured global/per-customer limits.

### 6.2 New Central table `pricing.CouponUsageQuotas`

Stores Central-issued finite coupon redemption quota per Branch, optionally scoped to a customer.

Required fields:
- CouponUsageQuotaId (Guid PK), CouponId, BranchId, nullable CustomerId, AllocatedUses, ConsumedUses, ValidFromUtc, ValidToUtc, QuotaStatus, IssuedAtUtc, IssuedByUserId, RowVersion.
- Central FK to Coupon and Branch; optional Customer FK.
- Branch-local projection uses the same quota ID and no cross-database FK.
- Allocated/consumed counters are non-negative; consumed cannot exceed allocated.
- Unique quota scope per Coupon + Branch + nullable Customer + ValidFromUtc using separate filtered indexes for branch-wide and customer-scoped rows. Uniqueness applies regardless of QuotaStatus; a new quota after revocation/exhaustion uses a new ValidFromUtc.
- Central ensures total quota allocation never exceeds MaximumTotalUses and customer-scoped allocation never exceeds MaximumUsesPerCustomer.

## 7. Redemption history and idempotency

- `PromotionRedemptions` is the general promotion-use event; `CouponRedemptions` is the coupon-specific event. A coupon redemption is not counted twice against a shared promotion limit.
- Branch creates durable local redemption evidence; Central retains the authoritative consolidated history after synchronization.
- Unique operation/transaction scope prevents duplicate redemptions. Same OperationId and same payload returns the original outcome; same key with a different payload is an integrity conflict.
- Redemption reversal is a compensating event/status transition; do not delete the original redemption.
- Offline quota counter decrement and redemption insertion are one Branch transaction.

## 8. Physical index and consistency requirements

- Unique PriceVersionNumber and PromotionVersionNumber.
- Unique ProductPrice per version/Product/ProductUnit/company-or-Branch scope, with separate filtered indexes for BranchId IS NULL and BranchId IS NOT NULL.
- Unique PromotionCode + Version; unique normalized CouponCode.
- `UX_PromotionRedemptions_Promotion_Transaction` unique on `(PromotionId, TransactionType, TransactionId, TransactionLineId)`; include TransactionType to distinguish invoice and order GUID namespaces, and allow one basket-level (NULL line) redemption per promotion/transaction.
- `UX_CouponRedemptions_Coupon_Transaction` unique on `(CouponId, TransactionType, TransactionId)`; include TransactionType to distinguish invoice and order GUID namespaces.
- Published versions and child price/promotion/coupon rows are immutable.
- Filtered unique active BranchPricingSnapshots row.
- Filtered unique active quota scope for each promotion/coupon and Branch/customer scope.
- Check positive version numbers, valid effective date ranges, non-negative monetary/quantity/usage values and allowed status/type values.
- All local projection relationships use local FKs only; Central-to-Branch references are GUID correlations.

## 9. Required tests

- Bootstrap with zero snapshots; reject POS sale completion until the first complete approved snapshot is activated.
- First publication creates the first active snapshot atomically; after bootstrap, every successful replacement leaves exactly one active row at commit.
- Concurrent publication attempts for the same Branch are serialized; duplicate/replayed publication is idempotent, and a failed replacement preserves the previous active snapshot.
- Atomic combined price/promotion publication with failure at each apply stage.
- Stale publication replay, same version/same hash, and same version/different hash.
- Branch-specific price exception and uniform fallback.
- Expired promotion with still-valid base price.
- Promotion ordering and deterministic tie-breaker.
- Explicit stacking compatibility and prevention of double-consumed quantity.
- Each ConditionType/Operator and RewardType schema validation.
- Global/per-customer coupon and promotion quota allocation cap under concurrent issuance.
- Offline quota consumption racing two POS transactions; duplicate redemption replay; reconnect reconciliation; quota revocation/reallocation.
- No Offline redemption of capped offers without a valid quota.

## 10. Approval record

The owner delegated detailed design decisions on 2026-11-28. The pricing/promotion physical decisions and initial allowlisted operator/reward catalogue are approved for mapping. `PromotionUsageQuotas` and `CouponUsageQuotas` are already represented in TD-13 (Central authority and finite Branch quota projections) and TD-14 (Central 1:N relationships). Their exact physical contracts remain in TD-32F §§6.1–6.2 and §11. Branch-local quota projections preserve the Central quota GUID, source version and payload hash, with no cross-database FK; the Branch implementation register explicitly records these projections. This reconciles the design documentation only and does not authorize DDL, EF Core or migrations.


## 11. Proposed quota physical column contract based on approved quota direction (2026-11-29)

The quota table fields listed in sections 6.1 and 6.2 are implemented with these exact SQL Server types and rules.

| Field | SQL Server type | Null | Rule |
|---|---|---:|---|
| PromotionUsageQuotaId / CouponUsageQuotaId | uniqueidentifier | No | Guid v4 PK |
| PromotionId / CouponId | uniqueidentifier | No | Central FK |
| BranchId | uniqueidentifier | No | Central FK → org.Branches |
| CustomerId | uniqueidentifier | Yes | Central FK → crm.Customers; NULL means Branch-wide quota |
| AllocatedUses | int | No | Default 0; >= 0 |
| ConsumedUses | int | No | Default 0; >= 0 and <= AllocatedUses |
| AllocatedQuantity | decimal(18,3) | No | Default 0; >= 0; promotion quotas only |
| ConsumedQuantity | decimal(18,3) | No | Default 0; >= 0 and <= AllocatedQuantity; promotion quotas only |
| ValidFromUtc / ValidToUtc | datetime2(3) | No | ValidToUtc > ValidFromUtc |
| QuotaStatus | tinyint | No | Pending=1 / Active=2 / Exhausted=3 / Revoked=4 / Expired=5 |
| IssuedAtUtc | datetime2(3) | No | UTC |
| IssuedByUserId | uniqueidentifier | No | Central actor FK → auth.Users |
| RowVersion | rowversion | No | Concurrency token |

For CouponUsageQuotas, quantity columns are omitted; coupon quotas count redemptions only. For PromotionUsageQuotas, quantity columns are present only when the promotion's approved cap includes benefit quantity; otherwise both remain zero and the application contract does not treat them as a quota dimension.

**Indexes and checks**
- Unique branch-wide quota scope: filtered unique index on (PromotionId, BranchId, ValidFromUtc) WHERE CustomerId IS NULL, and equivalent for CouponId.
- Unique customer quota scope: filtered unique index on (PromotionId, BranchId, CustomerId, ValidFromUtc) WHERE CustomerId IS NOT NULL, and equivalent for CouponId.
- Index (BranchId, QuotaStatus, ValidToUtc) for local allocation/expiry and reconciliation.
- CHECK AllocatedUses >= 0 AND ConsumedUses BETWEEN 0 AND AllocatedUses; quantity checks analogous.
- CHECK ValidToUtc > ValidFromUtc and QuotaStatus IN (1,2,3,4,5).
- Quota issuance/update uses rowversion plus an atomic conditional update so aggregate allocations cannot exceed configured global/customer caps. Unique scope indexes prevent duplicate quota rows for the same scope and validity start regardless of status; overlapping validity periods are rejected transactionally. A revoked/exhausted historical quota remains retained and a new quota uses a new ValidFromUtc.
- Branch projection uses the same quota GUID, Central source version and payload hash, with no cross-database FK. Branch consumption is committed atomically with the redemption record.


## 12. Numeric code CHECK constraints

The following named CHECK constraints are required for all persisted code columns in the Central pricing/promotion schema and the corresponding approved Branch read-only projections. Names are identical in each independent database; predicates are applied to the local table copy. These are design contracts, not executable DDL.

| Physical field | Code family | Required named CHECK | Exact predicate |
|---|---|---|---|
| `pricing.PriceVersions.VersionStatus` | PricingVersionStatus | `CK_PriceVersions_VersionStatus_Code` | `VersionStatus IN (1,2,3,4)` |
| `pricing.PromotionVersions.VersionStatus` | PricingVersionStatus | `CK_PromotionVersions_VersionStatus_Code` | `VersionStatus IN (1,2,3,4)` |
| `pricing.Promotions.PromotionScope` | PromotionScope | `CK_Promotions_PromotionScope_Code` | `PromotionScope IN (1,2)` |
| `pricing.Promotions.PromotionStatus` | PromotionStatus | `CK_Promotions_PromotionStatus_Code` | `PromotionStatus IN (1,2,3,4,5,6)` |
| `pricing.Promotions.CombinationMode` | CombinationMode | `CK_Promotions_CombinationMode_Code` | `CombinationMode IN (1,2)` |
| `pricing.PromotionConditions.LogicalOperator` | LogicalOperator | `CK_PromotionConditions_LogicalOperator_Code` | `LogicalOperator IN (1,2)` |
| `pricing.PromotionConditions.ConditionType` | ConditionType | `CK_PromotionConditions_ConditionType_Code` | `ConditionType IN (1,2,3,4)` |
| `pricing.PromotionConditions.Operator` | Operator | `CK_PromotionConditions_Operator_Code` | `Operator IN (1,2,3,4,5,6,7)` |
| `pricing.PromotionRewards.RewardType` | RewardType | `CK_PromotionRewards_RewardType_Code` | `RewardType IN (1,2,3,4)` |
| `pricing.Coupons.CouponStatus` | CouponStatus | `CK_Coupons_CouponStatus_Code` | `CouponStatus IN (1,2,3,4)` |
| `pricing.PromotionRedemptions.TransactionType` | PromotionRedemptionTransactionType | `CK_PromotionRedemptions_TransactionType_Code` | `TransactionType IN (1,2)` |
| `pricing.CouponRedemptions.TransactionType` | CouponRedemptionTransactionType | `CK_CouponRedemptions_TransactionType_Code` | `TransactionType IN (1,2)` |
| `pricing.CouponRedemptions.RedemptionStatus` | RedemptionStatus | `CK_CouponRedemptions_RedemptionStatus_Code` | `RedemptionStatus IN (1,2,3)` |
| `pricing.PromotionUsageQuotas.QuotaStatus` | QuotaStatus | `CK_PromotionUsageQuotas_QuotaStatus_Code` | `QuotaStatus IN (1,2,3,4,5)` |
| `pricing.CouponUsageQuotas.QuotaStatus` | QuotaStatus | `CK_CouponUsageQuotas_QuotaStatus_Code` | `QuotaStatus IN (1,2,3,4,5)` |

**Enforcement notes**

1. Apply each allowlist to the Central authority and every persisted Branch projection/event copy of the same table. The local database owns its constraint; no cross-database FK is introduced.
2. `PricingVersionStatus` is one shared lifecycle catalogue for PriceVersions and PromotionVersions, but each table receives its own named CHECK.
3. Promotion and coupon redemption transaction types remain separate code families even though their current numeric members match.
4. `Operator` permits the seven registry members at the row level. The narrower valid operator set for each ConditionType remains an additional Application/Domain validation; do not encode that cross-field rule as a misleading global allowlist.
5. `ConditionType` and `RewardType` are the closed TD-32F catalogues recorded in TD-34 Section 11.1. Unknown values must be rejected at persistence boundaries.
6. `QuotaStatus` has the same symbolic set for promotion and coupon quota rows, but each owning table has its own named constraint.



## 13. Pricing and Promotions FK delete-behavior audit — 2026-12-03

This section records delete actions only for local FK relationships explicitly identified by TD-19 and TD-14. Each enumerated physical FK uses SQL Server `ON DELETE NO ACTION`; EF Core must configure `DeleteBehavior.NoAction` explicitly. No Pricing/Promotions FK uses CASCADE, SET NULL or SET DEFAULT. Optionality remains a column-nullability rule and does not change the delete action.

### 13.1 Central-local FK inventory

| Principal | Dependent / FK | Delete action | Basis / reason |
|---|---|---|---|
| `pricing.PriceVersions` | `pricing.ProductPrices.PriceVersionId` | NO ACTION | TD-19 §3.2; preserve immutable versioned price rows. |
| `catalog.Products` | `pricing.ProductPrices.ProductId` | NO ACTION | TD-19 §3.2; preserve product-price history. |
| `catalog.ProductUnits` | `pricing.ProductPrices(ProductId, ProductUnitId)` | NO ACTION | TD-19 §3.2 and TD-14 §3; preserve same-product unit identity and price history. |
| `pricing.PromotionVersions` | `pricing.Promotions.PromotionVersionId` | NO ACTION | TD-19 §4.2 explicitly says restrict delete; preserve published promotion definitions. |
| `pricing.Promotions` | `pricing.PromotionConditions.PromotionId` | NO ACTION | TD-19 §4.3 explicitly says restrict delete; preserve condition rules. |
| `pricing.Promotions` | `pricing.PromotionRewards.PromotionId` | NO ACTION | TD-19 §4.4 explicitly says restrict delete; preserve reward rules. |
| `catalog.Products` | `pricing.PromotionConditions.ProductId` | NO ACTION | TD-19 §4.3 defines Central-local product references; preserve condition scope. |
| `catalog.ProductCategories` | `pricing.PromotionConditions.ProductCategoryId` | NO ACTION | TD-19 §4.3 defines Central-local category references; preserve condition scope. |
| `catalog.Products` | `pricing.PromotionRewards.TargetProductId` | NO ACTION | TD-19 §4.4 target-product consistency; preserve bonus/reward target identity. |
| `catalog.ProductUnits` | `pricing.PromotionRewards(TargetProductId, TargetProductUnitId)` | NO ACTION | TD-19 §4.4 target product/unit consistency; preserve reward unit identity. |
| `pricing.Promotions` | `pricing.Coupons.PromotionId` | NO ACTION | TD-19 §5.1; coupon validity and promotion-version relationship must remain auditable. |
| `pricing.Promotions` | `pricing.PromotionRedemptions.PromotionId` | NO ACTION | TD-14 §3 and TD-19 §5.2; retain actual use and reversal history. |
| `pricing.Coupons` | `pricing.CouponRedemptions.CouponId` | NO ACTION | TD-14 §3 and TD-19 §5.3; retain coupon redemption/reversal evidence. |
| `crm.Customers` | `pricing.PromotionRedemptions.CustomerId` (nullable) | NO ACTION | Customer identity is central; Branch stores only a typed GUID correlation. |
| `crm.Customers` | `pricing.CouponRedemptions.CustomerId` (nullable) | NO ACTION | Customer identity is central; Branch stores only a typed GUID correlation. |
| `pricing.PromotionRedemptions` | `pricing.CouponRedemptions.PromotionRedemptionId` | NO ACTION | TD-19 §5.3; local FK only when both records are colocated in the same database copy; otherwise the GUID is correlation data. |
| `pricing.Promotions` | `pricing.PromotionUsageQuotas.PromotionId` | NO ACTION | TD-32F §6.1; preserve finite issued quota history. |
| `org.Branches` | `pricing.PromotionUsageQuotas.BranchId` | NO ACTION | TD-32F §6.1; retain Branch quota allocation and reconciliation evidence. |
| `crm.Customers` | `pricing.PromotionUsageQuotas.CustomerId` (nullable) | NO ACTION | TD-32F §6.1; retain customer-specific quota history; NULL remains Branch-wide scope. |
| `auth.Users` | `pricing.PromotionUsageQuotas.IssuedByUserId` | NO ACTION | TD-32F §11; retain quota issuer identity. |
| `pricing.Coupons` | `pricing.CouponUsageQuotas.CouponId` | NO ACTION | TD-32F §6.2; preserve finite coupon quota history. |
| `org.Branches` | `pricing.CouponUsageQuotas.BranchId` | NO ACTION | TD-32F §6.2; retain Branch quota allocation and reconciliation evidence. |
| `crm.Customers` | `pricing.CouponUsageQuotas.CustomerId` (nullable) | NO ACTION | TD-32F §6.2; retain customer-specific quota history; NULL remains Branch-wide scope. |
| `auth.Users` | `pricing.CouponUsageQuotas.IssuedByUserId` | NO ACTION | TD-32F §11; retain quota issuer identity. |
| `auth.Users` | `pricing.PriceVersions.CreatedByUserId` | NO ACTION | Required Central Employee creator; TD-19 §5.6 and TD-32A §14.4. |
| `auth.Users` | `pricing.PriceVersions.ApprovedByUserId` (nullable) | NO ACTION | Optional Central Employee approver; must be populated with approval metadata. |
| `auth.Users` | `pricing.ProductPrices.CreatedByUserId` | NO ACTION | Required Central Employee creator; TD-19 §5.6 and TD-32A §14.4. |
| `auth.Users` | `pricing.ProductPrices.ApprovedByUserId` | NO ACTION | Required Central Employee approver; TD-19 §3.2. |
| `auth.Users` | `pricing.PromotionVersions.CreatedByUserId` | NO ACTION | Required Central Employee creator; TD-19 §5.6. |
| `auth.Users` | `pricing.PromotionVersions.ApprovedByUserId` (nullable) | NO ACTION | Optional Central Employee approver; must be populated with approval metadata. |
| `auth.Users` | `pricing.Promotions.CreatedByUserId` | NO ACTION | Required Central Employee creator; TD-19 §5.6. |
| `auth.Users` | `pricing.Promotions.ApprovedByUserId` (nullable) | NO ACTION | Optional Central Employee approver; must be populated with approval metadata. |
| `auth.Users` | `pricing.Coupons.CreatedByUserId` | NO ACTION | Required Central Employee creator; TD-19 §5.6. |
| `auth.Users` | `pricing.Coupons.ApprovedByUserId` (nullable) | NO ACTION | Optional Central Employee approver; must be populated with approval metadata. |

### 13.2 Branch-local copies and cross-database correlations

Every FK in the following matrix is local to the Branch database and uses `ON DELETE NO ACTION`. It applies only to the corresponding Branch projection rows included in the same approved publication. The same relationships are independently enforced in Central by §13.1 against Central-local rows; no FK crosses the Central/Branch database boundary.

| Branch-local principal | Branch-local dependent / FK | Applicability and invariant |
|---|---|---|
| `pricing.PriceVersions` | `pricing.ProductPrices.PriceVersionId` | The projected price row references the exact local price-version row applied with the same publication. |
| `catalog.Products` | `pricing.ProductPrices.ProductId` | The price row references the local projected product. |
| `catalog.ProductUnits` | `pricing.ProductPrices(ProductId, ProductUnitId)` | Composite FK proves the selling unit belongs to the same projected product. |
| `pricing.PromotionVersions` | `pricing.Promotions.PromotionVersionId` | The projected promotion references its local publication version. |
| `pricing.Promotions` | `pricing.PromotionConditions.PromotionId`; `pricing.PromotionRewards.PromotionId` | Condition and reward rows cannot outlive or reference a different local promotion. |
| `catalog.Products` | `pricing.PromotionConditions.ProductId`; `pricing.PromotionRewards.TargetProductId` | Optional target references are local when the catalogue projection is included; NULL values remain valid. |
| `catalog.ProductCategories` | `pricing.PromotionConditions.ProductCategoryId` | Optional category scope references the local projected category when present. |
| `catalog.ProductUnits` | `pricing.PromotionRewards(TargetProductId, TargetProductUnitId)` | Composite FK proves the optional target unit belongs to the same target product; nullable tuple is not enforced when either component is NULL. |
| `pricing.Promotions` | `pricing.Coupons.PromotionId` | Required when Coupons are included in the Branch publication. |
| `pricing.Promotions` | `pricing.PromotionRedemptions.PromotionId` | Local redemption event must reference the locally projected promotion; Central copy independently references Central Promotions. |
| `pricing.Promotions` | `pricing.PromotionUsageQuotas.PromotionId` | A Branch quota projection is usable only when the corresponding Promotion is in the same active publication. |
| `pricing.Coupons` | `pricing.CouponRedemptions.CouponId` | Required when Coupons are included in the Branch publication. |
| `pricing.Coupons` | `pricing.CouponUsageQuotas.CouponId` | A Branch coupon-quota projection is usable only when the corresponding Coupon is in the same active publication. |
| `pricing.PromotionRedemptions` | `pricing.CouponRedemptions.PromotionRedemptionId` | Local FK when the general promotion redemption and coupon redemption are persisted in the same Branch database; Central applies its own local FK to its synchronized copies. |

- `BranchPricingSnapshots` stores applied version numbers and payload hash as publication evidence; PriceVersionNumber/PromotionVersionNumber are not FKs to Central version rows.
- Branch quota projections preserve the Central quota GUID, source version and payload hash. `CreatedByUserId`, `ApprovedByUserId` and `IssuedByUserId` in every Branch pricing/promotion projection are Central-owned actor GUID provenance only; Branch has no local auth.Users FK and must not resolve them against local Employee/session identities. `CustomerId` and `BranchId` remain Central-owned scope correlations in Branch; do not infer local CRM or Branch master FKs from these columns.
- `PromotionRedemptions` and `CouponRedemptions` use the closed typed source map in TD-19 §5.2–§5.3: `POSInvoice=1` maps to Branch `sales.SalesInvoices` / `sales.SalesInvoiceLines` and to their Central synchronized immutable history; `OnlineOrder=2` maps to Central `online.Orders` / `online.OrderLines`. A line ID, when present, must belong to the exact header identified by TransactionId. The owning transaction validates these relationships atomically; no generic polymorphic TransactionId/TransactionLineId FK is created.
- Central `CustomerId` columns have nullable NO ACTION FKs to `crm.Customers`; Branch CustomerId remains a Central GUID correlation and is checked against the POS invoice snapshot when present. OnlineOrder CustomerId must match the Central Order.CustomerId. BranchId is authenticated source context for POS and must be populated from the sync envelope in Central; OnlineOrder BranchId is required and must match the assigned Branch. It is not a cross-database FK.
- A CouponRedemption must match its linked PromotionRedemption's TransactionType, TransactionId and CustomerId, and the Coupon's PromotionId must equal the linked PromotionRedemption.PromotionId; validate atomically in the owning database transaction.
- TransactionType numeric assignments remain separate for `PromotionRedemptionTransactionType` and `CouponRedemptionTransactionType` in TD-34 (POSInvoice=1, OnlineOrder=2). Unknown types and mismatched source/header/line/customer/Branch tuples are rejected. Unique indexes include TransactionType as specified in §8.
- The same-database NO ACTION rule applies independently to Central synchronized copies; a Central copy must never reference a Branch database row.

### 13.3 Retention rule and audit boundary

Published price/promotion versions and their children are immutable. Redemptions are reversed through compensating status/event transitions, not deletion. Quotas are retained after exhaustion/revocation and replaced by a new validity period; they are not physically deleted. Consequently, all enumerated local FKs use NO ACTION. This is a focused documentation-level Pricing/Promotions delete-action slice, not the final whole-package FK audit. It does not authorize EF Core mappings, DbContexts, DDL or migrations.


## 14. Named row-local CHECK constraints — Pricing and Promotions

The following row-local CHECK constraints use deterministic TD-26 names and identical predicates in each independent database copy where the table is persisted (Central authority and the approved Branch projection/event copy). They complement the numeric-code CHECKs in §12. They are design declarations, not executable DDL.

| Database copies | Table | Required named CHECK | Exact predicate |
|---|---|---|---|
| Central + Branch projections | `pricing.PriceVersions` | `CK_PriceVersions_VersionNumber_Positive` | `VersionNumber > 0` |
| Central + Branch projections | `pricing.PriceVersions` | `CK_PriceVersions_EffectivePeriod_Valid` | `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc` |
| Central + Branch projections | `pricing.ProductPrices` | `CK_ProductPrices_UnitPrice_NonNegative` | `UnitPrice >= 0` |
| Central + Branch projections | `pricing.ProductPrices` | `CK_ProductPrices_EffectivePeriod_Valid` | `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc` |
| Central + Branch projections | `pricing.PromotionVersions` | `CK_PromotionVersions_VersionNumber_Positive` | `VersionNumber > 0` |
| Central + Branch projections | `pricing.PromotionVersions` | `CK_PromotionVersions_EffectivePeriod_Valid` | `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc` |
| Central + Branch projections | `pricing.Promotions` | `CK_Promotions_Version_Positive` | `Version > 0` |
| Central + Branch projections | `pricing.Promotions` | `CK_Promotions_EffectivePeriod_Valid` | `EffectiveToUtc > EffectiveFromUtc` |
| Central + Branch projections | `pricing.Promotions` | `CK_Promotions_BenefitLimits_NonNegative` | `(MaxBenefitQuantityPerOrder IS NULL OR MaxBenefitQuantityPerOrder >= 0) AND (MaxBenefitQuantityPerCustomer IS NULL OR MaxBenefitQuantityPerCustomer >= 0) AND (MaxUsesPerCustomer IS NULL OR MaxUsesPerCustomer >= 0)` |
| Central + Branch projections | `pricing.PromotionConditions` | `CK_PromotionConditions_ConditionGroup_NonNegative` | `ConditionGroup >= 0` |
| Central + Branch projections | `pricing.PromotionConditions` | `CK_PromotionConditions_NumericThresholds_NonNegative` | `(MinimumQuantity IS NULL OR MinimumQuantity >= 0) AND (MinimumOrderAmount IS NULL OR MinimumOrderAmount >= 0)` |
| Central + Branch projections | `pricing.PromotionRewards` | `CK_PromotionRewards_NumericValues_NonNegative` | `(DiscountPercent IS NULL OR DiscountPercent >= 0) AND (DiscountAmount IS NULL OR DiscountAmount >= 0) AND (FixedUnitPrice IS NULL OR FixedUnitPrice >= 0) AND (RewardQuantity IS NULL OR RewardQuantity >= 0) AND (MaximumDiscountAmount IS NULL OR MaximumDiscountAmount >= 0)` |
| Central + Branch projections | `pricing.PromotionRedemptions` | `CK_PromotionRedemptions_DiscountAmount_NonNegative` | `DiscountAmount >= 0` |
| Central + Branch projections | `pricing.PromotionRedemptions` | `CK_PromotionRedemptions_AppliedQuantity_Positive_WhenPresent` | `AppliedQuantity IS NULL OR AppliedQuantity > 0` |
| Central + Branch projections | `pricing.Coupons` | `CK_Coupons_ValidityPeriod_Valid` | `ValidToUtc > ValidFromUtc` |
| Central + Branch projections | `pricing.Coupons` | `CK_Coupons_MinimumOrderAmount_NonNegative` | `MinimumOrderAmount IS NULL OR MinimumOrderAmount >= 0` |
| Central + Branch projections | `pricing.Coupons` | `CK_Coupons_UsageLimits_Positive_WhenPresent` | `(MaximumTotalUses IS NULL OR MaximumTotalUses > 0) AND (MaximumUsesPerCustomer IS NULL OR MaximumUsesPerCustomer > 0)` |
| Central + Branch projections | `pricing.PromotionUsageQuotas` | `CK_PromotionUsageQuotas_UseBounds` | `AllocatedUses >= 0 AND ConsumedUses BETWEEN 0 AND AllocatedUses` |
| Central + Branch projections | `pricing.PromotionUsageQuotas` | `CK_PromotionUsageQuotas_QuantityBounds` | `AllocatedQuantity >= 0 AND ConsumedQuantity BETWEEN 0 AND AllocatedQuantity` |
| Central + Branch projections | `pricing.PromotionUsageQuotas` | `CK_PromotionUsageQuotas_ValidityPeriod_Valid` | `ValidToUtc > ValidFromUtc` |
| Central + Branch projections | `pricing.CouponUsageQuotas` | `CK_CouponUsageQuotas_UseBounds` | `AllocatedUses >= 0 AND ConsumedUses BETWEEN 0 AND AllocatedUses` |
| Central + Branch projections | `pricing.CouponUsageQuotas` | `CK_CouponUsageQuotas_ValidityPeriod_Valid` | `ValidToUtc > ValidFromUtc` |

The following remain outside row-local CHECK enforcement and require Application/Domain validation or transactional tests: exact RewardType-to-value-field population, ConditionType-to-Operator compatibility, promotion/coupon effective-period overlap across rows, global/per-customer quota aggregate caps, redemption uniqueness/operation idempotency and atomic quota consumption. Do not represent these cross-row or lifecycle invariants as a single-row CHECK.

**Runtime test requirement:** for every named CHECK in this section, execute positive and negative SQL Server 2025 cases in Central and each Branch copy where the table is persisted; verify the constraint is enabled and trusted after initial deployment and after data backfill.

## 15. BranchPricingSnapshots physical table mapping and activation boundary

The Branch-local `pricing.BranchPricingSnapshots` table is the durable activation record for the complete, atomically published catalogue/pricing/promotion/coupon snapshot. This is one independent Branch database per Branch; the physical table therefore has no `BranchId` column and no FK to Central version rows. Central version numbers are immutable publication correlations, not local relational parents.

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| BranchPricingSnapshotId | uniqueidentifier | No | PK; Guid v4 |
| PriceVersionNumber | bigint | No | Last successfully applied Central price version; > 0 |
| PromotionVersionNumber | bigint | No | Last successfully applied Central promotion/coupon publication version; > 0 |
| AppliedAtUtc | datetime2(3) | No | UTC time at which the complete combined publication became active |
| PayloadHash | binary(32) | No | SHA-256 hash of the canonical complete combined publication payload |
| IsActive | bit | No | Marks the currently active combined publication |
| RowVersion | rowversion | No | Local concurrency token |

**Constraints and lifecycle**
- Named CHECK `CK_BranchPricingSnapshots_VersionNumbers_Positive`: `PriceVersionNumber > 0 AND PromotionVersionNumber > 0`.
- Unique filtered index `UX_BranchPricingSnapshots_OneActive` on `IsActive` WHERE `IsActive = 1`; this enforces at most one active snapshot in this Branch database.
- Zero rows/zero active snapshots are permitted only before the first complete approved publication is successfully applied. Until then, price-dependent Branch operations fail closed as not-ready.
- After bootstrap, exactly one active row must exist at every committed operational state. A replacement validates and applies the complete publication, deactivates the previous row, activates the new row and commits in one serialized Branch transaction. Any failure rolls back and preserves the previous active row; no committed zero-active interval is permitted.
- `AppliedAtUtc` records successful activation; failed attempts do not advance it. `PayloadHash` is compared with the canonical publication hash for replay/conflict detection. Replaying the same version/hash is idempotent; the same version with a different hash is rejected for reconciliation.
- The filtered unique index proves at-most-one only. The transaction protocol and lifecycle tests prove post-bootstrap existence and atomic replacement. No Branch-local price snapshot is created or extended by users, and no stale/default price fallback is permitted.

This mapping makes the approved TD-19 §3.3 logical/column contract explicit in the physical register. It is design documentation; it does not claim deployed DDL or authorize EF Core/migrations.