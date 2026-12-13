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

**Disposition — design reconciled (2026-12-09); SQL Server 2025 contract evidence recorded in PR #313 (2026-12-13):** all nine listed Central actor fields have Central-local `ON DELETE NO ACTION` FKs to `auth.Users(UserId)`. The test accepts valid actors, rejects an unknown actor (547), blocks deletion of a referenced user, and verifies all nine FKs are enabled/trusted. Branch read-only projections accept the same Central actor GUIDs as correlation data with no local Identity FK. This proves the isolated contract DDL only; no production deployment, migration parity or Branch publication runtime is claimed.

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

**Disposition — design reconciled (2026-12-08); SQL Server 2025 contract evidence recorded in PR #313 (2026-12-13):** all 17 deterministic row-local/localized-pair CHECKs defined in TD-32B §16 were executed against both Central and Branch isolated contract databases. Positive fixtures were accepted; each corresponding invalid row was rejected (547); both databases reported exactly the 17 expected constraints enabled and trusted in `sys.check_constraints`. The exact approved predicates and owning copies remain as specified in TD-32B §16 and TD-36 §14/TD-37. Category-cycle prevention, effective-period overlap, exactly-one-base-unit activation and definition-ValueType matching remain Application/transaction contracts. No production DDL, EF mapping or migration is implied.

### F-42-03 — ProductRequestLines.ProposedAdditionalInfo has no explicit structured-payload contract

**Severity:** Medium — payload validation and compatibility ambiguity.

TD-16 §3.11 defines `ProposedAdditionalInfo nvarchar(max)` as structured proposal data validated at Central, but does not specify its encoding, schema/version, maximum payload size, or rejection behavior for unsupported fields. TD-26 §5 requires JSON-designated payload columns to have SQL `ISJSON` checks where supported and versioned application-schema validation.

**Required decision/reconciliation:** specify whether this field is JSON or another explicit representation. If JSON, define the schema version, allowed shape/size and exact `ISJSON` CHECK name/predicate, with Central validation against the supported version. If it is not JSON, document the serialization format and strict validation contract. Do not infer a JSON contract solely from the phrase “structured data.”

**Disposition — design reconciled (2026-12-08). SQL Server 2025 contract evidence recorded:** `ProductRequestPayloadContractTests` executes the two approved CHECKs against SQL Server 2025. It accepts NULL, a version-1 JSON object and an exact 16,384-byte payload; rejects malformed JSON, a JSON array and an over-limit 16,386-byte payload; and verifies both CHECKs are enabled and trusted in `sys.check_constraints`. Strict `schemaVersion`/property validation remains an Application ingress responsibility and is not claimed by the SQL test. The test uses isolated contract DDL; no production deployment, EF mapping or migration is implied.

## 5. Additional evidence gates

- SQL Server 2025 tests must prove positive/negative behavior for SKU/CategoryCode collation uniqueness, barcode uniqueness/leading-zero preservation, ProductUnit base-unit and composite-key rules, conversion/component CHECKs, typed-value exclusivity, request status and media metadata. PR #313 now covers the 17 row-local/localized-pair CHECKs and nine Central actor FKs; the remaining cases in this bullet are not claimed by that PR.
- Verify all relevant SQL constraints are enabled and trusted and that FK delete actions are NO ACTION.
- Effective-date overlap, product activation/base-unit validation, category-cycle checks and composite-product cycle checks require concurrency/transaction tests at their documented Application/Domain boundaries.
- ProductMedia still requires production decisions for upload size/dimension limits, object-storage access control, content-signature validation, and protected StorageKey lifecycle.
- The Branch read-only projection must be tested for atomic versioned publication/application and for absence of local catalogue write paths.
- Full 226-table audit, explicit whole-package Central/Branch sign-off and SQL Server runtime evidence remain outstanding.

## 6. Batch disposition

- TD-13 Product Catalog source crosswalk: **15/15 located**.
- Central/Branch ownership and bilingual mapping: **documented at source level; projection runtime proof pending**.
- F-42-01: **design reconciled; nine Central actor FKs and Branch correlation-only projection behavior verified on SQL Server 2025 in PR #313**. F-42-02: **all 17 named row-local/localized-pair CHECKs verified on Central and Branch SQL Server 2025 contract databases in PR #313**. F-42-03: **SQL Server 2025 JSON/size contract evidence recorded** in `ProductRequestPayloadContractTests`; strict Application schema validation remains open. All new tests use isolated contract DDL; no production schema, EF mapping or migration is implied.
- EF Core entities/configurations, DbContexts, DDL and migrations: **still blocked**.

Next audit batch should cover Suppliers and Procurement using TD-13 §3.3, TD-14 §4, TD-17 and TD-32C. Findings must be recorded before any physical mapping is changed.
