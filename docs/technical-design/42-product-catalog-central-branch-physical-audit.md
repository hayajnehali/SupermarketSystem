# TD-42 — Product Catalog Central/Branch Physical Audit (Batch 2)

**Date:** 2026-12-05  
**Baseline:** `master` after PR #240 merge (`4a2c53dff0eb24b745914114dc8ede914512bdbf`)  
**Scope:** TD-13 §3.2 Product Catalog inventory; TD-14 §3 relationships; TD-16 table specifications; TD-32B physical refinements; TD-32K bilingual column contract.  
**Status:** Inventory/source crosswalk and targeted physical-contract review completed; findings remain open. Not final schema approval.

## 1. Audit method and limits

This batch checks all Product Catalog inventory entries for an authoritative table specification, Central/Branch ownership consistency, bilingual column parity, documented local FK/delete behavior, numeric CHECK coverage, and row-local physical invariants.

A table's presence in TD-16 is not proof that every physical detail has been approved or executed. This report distinguishes source crosswalk coverage from enforcement completeness. No live SQL Server catalog or migration was available for runtime verification. No EF Core or DDL changes are authorized by this audit.

## 2. TD-13 inventory-to-source crosswalk

All 15 Product Catalog tables listed in TD-13 §3.2 have detailed table specifications in TD-16. The physical supplements refine selected structures and apply the bilingual mapping to Central authorities and Branch read-only projections.

| # | Table | Detailed source | Physical supplement / reconciliation |
|---:|---|---|---|
| 1 | `catalog.ProductCategories` | TD-16 §3.1 | TD-32B §§2.8, 10, 14; TD-32K §3 |
| 2 | `catalog.ProductBranchAvailability` | TD-16 §3.4 | TD-32B §§11.1, 14 |
| 3 | `catalog.Brands` | TD-16 §3.2 | TD-32K §3 |
| 4 | `catalog.Countries` | TD-16 §3.2 | TD-32K §3 |
| 5 | `catalog.ProductRequests` | TD-16 §3.11 | TD-32B §2.6 and §14; TD-32K §3 |
| 6 | `catalog.ProductRequestLines` | TD-16 §3.11 | TD-32B §14; TD-32K §3 |
| 7 | `catalog.ProductRequestDecisions` | TD-16 §3.11 | TD-32B §§11.1, 14 |
| 8 | `catalog.Products` | TD-16 §3.3 | TD-32B §§2.1, 14; TD-32K §3 |
| 9 | `catalog.ProductBarcodes` | TD-16 §3.5 | TD-32B §§2.2, 11.1, 14 |
| 10 | `catalog.ProductUnits` | TD-16 §3.6 | TD-32B §§2.3, 2.3.1, 14; TD-32K §3 |
| 11 | `catalog.ProductUnitConversions` | TD-16 §3.7 | TD-32B §§13.1, 14 |
| 12 | `catalog.CompositeProductComponents` | TD-16 §3.8 | TD-32B §§13.2, 14 |
| 13 | `catalog.ProductAttributeDefinitions` | TD-16 §3.9 | TD-32B §§2.4, 5, 14; TD-32K §3 |
| 14 | `catalog.ProductAttributes` | TD-16 §3.9 | TD-32B §§2.4, 5, 14; TD-32K §§3, 4, 8 |
| 15 | `catalog.ProductMedia` | TD-16 §3.10 | TD-32B §§2.5, 11.1, 12, 14; TD-32K §§3, 8 |

**Crosswalk result:** 15/15 inventory entries have an identifiable detailed table specification. The physical supplements cover the bilingual fields, approved code families, added conversion/component mappings and local FK delete behavior. This is source coverage, not a final field-level pass.

## 3. Reconciliations confirmed

1. **Central authority / Branch projection:** Central owns Product Catalog writes. Branch copies are read-only projections applied from authenticated, versioned publications. No cross-database FK is introduced.
2. **Identifiers:** SKU and CategoryCode preserve the submitted text while enforcing case-insensitive, accent-sensitive uniqueness through the approved SQL collation. Barcode canonicalization trims surrounding whitespace only and preserves leading zeros.
3. **Units:** each active Product has exactly one inventory base unit; draft Products may be incomplete. The filtered unique index guarantees at most one base unit, while Domain validation requires one before activation. Unit deactivation preserves historical references and cannot deactivate the active Product's base unit.
4. **Product attributes:** typed values use Text=1, Number=2, Boolean=3, Date=4. Text is one logical group containing both Arabic and English values. Category inheritance applies to definitions, not values; product values remain product-specific.
5. **Composite products and conversions:** unit ownership is protected by composite keys/FKs. Conversion factors are directional decimal(18,6); business quantities remain decimal(18,3). Inverse conversions are not inferred. Component cycles and effective-period overlaps are validated transactionally in the application/domain boundary.
6. **Requests:** Branch-origin and Central received copies preserve the same request/line GUIDs without cross-database FKs. Central decisions are append-only and do not automatically create or activate a Product.
7. **Bilingual contract:** TD-32K defines paired Arabic/English columns with matching names, lengths and nullability in Central and Branch projections. Required pairs are NOT NULL; optional pairs must be both NULL or both NOT NULL.
8. **Delete behavior:** TD-32B §14 specifies NO ACTION for the listed Product Catalog FKs. The audit does not infer cascade behavior from EF Core conventions.

## 4. Findings requiring resolution

### F-42-01 — Central Product Catalog actor references lack explicit FK/projection rules

**Severity:** High — actor referential-integrity and projection ambiguity.

TD-16 describes the following fields as Central actor references:

- `catalog.ProductCategories.CreatedByUserId`, `UpdatedByUserId`
- `catalog.Products.CreatedByUserId`, `UpdatedByUserId`, `DeactivatedByUserId`
- `catalog.ProductBranchAvailability.UpdatedByUserId`
- `catalog.ProductBarcodes.CreatedByUserId`
- `catalog.ProductMedia.CreatedByUserId`
- `catalog.ProductRequestDecisions.DecidedByUserId`

TD-14 §3 does not list their relationships to `auth.Users`, and TD-32B §14's FK/delete matrix does not enumerate these actor references. This leaves unclear whether they are enforced Central-local user FKs or merely GUID references. The same issue affects how those actor IDs are represented in Branch read-only projections, where Central users are not local Branch principals.

**Required decision/reconciliation:** for each listed actor field, explicitly state whether the Central row has a local FK to `auth.Users(UserId)` with NO ACTION, and whether a Branch projection carries the originating Central actor GUID as correlation data without a local FK. If any field is intentionally not an FK, document the validation/audit boundary and reason. Reconcile the selected relationships in TD-14 and TD-32B §14. Do not add a Branch FK to a nonexistent local Identity store.

**Disposition — design reconciled (2026-12-09):** every listed Central actor field now has an explicit Central-local `ON DELETE NO ACTION` FK to `auth.Users(UserId)`, enumerated in TD-32B §14 and TD-14 §3: `ProductCategories.CreatedByUserId`/`UpdatedByUserId`, `Products.CreatedByUserId`/`UpdatedByUserId`/`DeactivatedByUserId`, `ProductBranchAvailability.UpdatedByUserId`, `ProductBarcodes.CreatedByUserId`, `ProductMedia.CreatedByUserId` and `ProductRequestDecisions.DecidedByUserId`. Branch read-only projections carry the originating Central actor GUID as correlation data with no local FK, because Branch has no local Identity store; no Branch FK to a nonexistent store is created. No column or table is added. SQL Server 2025 evidence remains pending.

### F-42-02 — Several row-local CHECK contracts have no stable constraint names

**Severity:** Medium — physical implementation/source-manifest traceability gap.

TD-26 §7 calls for row-local CHECK constraints wherever possible and TD-26 §2 defines stable constraint naming. The Product Catalog specifications describe these row-local predicates without assigning deterministic names in the source documents:

- TD-16 §3.1: `DisplayOrder >= 0` and `ParentCategoryId <> ProductCategoryId` for ProductCategories.
- TD-16 §3.4: valid ProductBranchAvailability effective period (`EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc`).
- TD-16 §3.6: ProductUnits `QuantityPrecision BETWEEN 0 AND 3`.
- TD-16 §3.9: non-negative attribute display order and the exactly-one typed-value-group predicate.
- TD-16 §3.10: ProductMedia `SizeBytes > 0`.
- TD-32K §8: pair checks for every optional localized pair, including descriptions, unit labels, text attribute values, media alt text and ProductRequestLines proposal fields.

The named code checks and TD-32B §13 conversion/component checks are separately identified; this finding concerns the additional row-local rules above.

**Required decision/reconciliation:** assign stable names following TD-26 §2, record exact predicates and owning database copies, and add every named rule to TD-36/TD-37. Confirm which constraints apply to Central only and which must also exist on Branch projections. Do not treat Application validation as a replacement for row-local CHECK enforcement where TD-26 requires a database CHECK.

**Disposition — design reconciled (2026-12-08):** 17 deterministic names are assigned per TD-26 §2 in TD-32B §16 — eight row-local CHECKs in §16.1 (`CK_ProductCategories_DisplayOrder_NonNegative`, `CK_ProductCategories_DifferentParent`, `CK_ProductBranchAvailability_EffectivePeriod_Valid`, `CK_ProductUnits_QuantityPrecision_Valid`, `CK_ProductAttributeDefinitions_DisplayOrder_NonNegative`, `CK_ProductAttributes_DisplayOrder_NonNegative`, `CK_ProductAttributes_ValueGroup_ExactlyOne`, `CK_ProductMedia_SizeBytes_Positive`) and nine localized-pair CHECKs in §16.2 (descriptions, unit labels, media alt text and the three ProductRequestLines proposal pairs), each with its exact predicate and owning database copies (Central + Branch projection for master tables; Branch-origin request copy + Central review copy for ProductRequestLines). TD-16 §§3.1/3.4/3.6/3.9/3.10/3.11 and TD-32K §8 now cite the names, and all 17 are indexed in TD-36 §14 and TD-37. `CK_ProductAttributes_ValueGroup_ExactlyOne` uses the four-disjunct typed-value-group predicate and also enforces the bilingual text pair, so no separate pair CHECK exists for it. Category-cycle prevention, effective-period overlap, exactly-one-base-unit activation and definition-ValueType matching remain Application/transaction contracts because a row-local CHECK cannot inspect another row. SQL Server 2025 positive/negative tests remain pending; no column, table, DDL or migration is introduced.

### F-42-03 — ProductRequestLines.ProposedAdditionalInfo has no explicit structured-payload contract

**Severity:** Medium — payload validation and compatibility ambiguity.

TD-16 §3.11 defines `ProposedAdditionalInfo nvarchar(max)` as structured proposal data validated at Central, but does not specify its encoding, schema/version, maximum payload size, or rejection behavior for unsupported fields. TD-26 §5 requires JSON-designated payload columns to have SQL `ISJSON` checks where supported and versioned application-schema validation.

**Required decision/reconciliation:** specify whether this field is JSON or another explicit representation. If JSON, define the schema version, allowed shape/size and exact `ISJSON` CHECK name/predicate, with Central validation against the supported version. If it is not JSON, document the serialization format and strict validation contract. Do not infer a JSON contract solely from the phrase “structured data.”

**Disposition — design reconciled (2026-12-08):** `ProductRequestLines.ProposedAdditionalInfo` is designated JSON: an optional version-1 envelope (integer `schemaVersion = 1` plus a `proposal` object) validated at Central by the strict `product-request-proposal/v1` Application schema, capped at 16,384 bytes measured with `DATALENGTH`. Named CHECKs `CK_ProductRequestLines_ProposedAdditionalInfo_Json` (`ProposedAdditionalInfo IS NULL OR ISJSON(ProposedAdditionalInfo, OBJECT) = 1`) and `CK_ProductRequestLines_ProposedAdditionalInfo_Size` (`ProposedAdditionalInfo IS NULL OR DATALENGTH(ProposedAdditionalInfo) <= 16384`) are declared in TD-32B §15, recorded in TD-16 §3.11 and indexed in TD-36 §13/TD-37. Malformed JSON, unsupported versions or unknown properties are rejected at ingress. SQL Server 2025 positive/negative JSON and byte-limit tests remain pending; no column, table, DDL or migration is introduced.

## 5. Additional evidence gates

- SQL Server 2025 tests must prove positive/negative behavior for SKU/CategoryCode collation uniqueness, barcode uniqueness/leading-zero preservation, ProductUnit base-unit and composite-key rules, conversion/component CHECKs, typed-value exclusivity, localized pairs, request status and media metadata.
- Verify all relevant SQL constraints are enabled and trusted and that FK delete actions are NO ACTION.
- Effective-date overlap, product activation/base-unit validation, category-cycle checks and composite-product cycle checks require concurrency/transaction tests at their documented Application/Domain boundaries.
- ProductMedia still requires production decisions for upload size/dimension limits, object-storage access control, content-signature validation, and protected StorageKey lifecycle.
- The Branch read-only projection must be tested for atomic versioned publication/application and for absence of local catalogue write paths.
- Full 226-table audit, explicit whole-package Central/Branch sign-off and SQL Server runtime evidence remain outstanding.

## 6. Batch disposition

- TD-13 Product Catalog source crosswalk: **15/15 located**.
- Central/Branch ownership and bilingual mapping: **documented at source level; projection runtime proof pending**.
- F-42-01: **design reconciled 2026-12-09** (Central actor FK enumeration in TD-32B §14/TD-14 §3; SQL Server 2025 evidence pending). F-42-02 and F-42-03: **design reconciled 2026-12-08** (named row-local CHECKs and payload contract respectively; SQL Server 2025 evidence pending). No schema shape was changed by this audit.
- EF Core entities/configurations, DbContexts, DDL and migrations: **still blocked**.

Next audit batch should cover Suppliers and Procurement using TD-13 §3.3, TD-14 §4, TD-17 and TD-32C. Findings must be recorded before any physical mapping is changed.
