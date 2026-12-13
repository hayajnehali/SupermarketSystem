# TD-32B — Central Product Catalog Physical Schema Decisions

**Version:** 0.3  
**Status:** Delegated design approval — approved for physical mapping.  
**Date:** 2026-11-28  
**Depends on:** TD-16, TD-26, TD-27, TD-28, TD-30 and TD-31.

## 1. Authority and scope

This document resolves the Product Catalog technical risks in TD-16 using the design authority delegated by the project owner. It supplements TD-16; it does not replace its detailed table definitions. Central remains the sole catalogue authority. Branch catalogues are read-only, versioned projections.

## 2. Approved physical decisions

### 2.1 Product identity and SKU
- SKU is globally unique across the company, centrally assigned, immutable after activation/operational use, and stored as `nvarchar(60)`.
- Preserve the exact SKU text supplied by the user; never trim, uppercase, lowercase or otherwise normalize.
- Reject empty SKUs and any whitespace within the SKU rather than silently correcting the input.
- Compare SKU values case-insensitively while preserving their original casing. The SQL Server SKU column uses an explicit case-insensitive, accent-sensitive collation, and a unique index enforces company-wide uniqueness.
- A different size/type that is sold as a distinct product receives a distinct ProductId and SKU.
- ProductId is the stable relational identity; SKU is the immutable business identifier.

### 2.2 Barcode normalization and uniqueness
- Store both the submitted/display value and a canonical value only where preserving the submitted representation is operationally useful; the canonical value is the uniqueness/search key.
- Trim surrounding whitespace. Never silently remove leading zeros.
- Apply symbology-specific validation. For GS1 GTIN formats, validate permitted length and check digit before activation. Do not apply one universal transformation to all barcode symbologies.
- Store BarcodeType with the canonical value; the same active canonical retail barcode cannot identify two products. A barcode can be deactivated but historical references remain.
- Enforce a filtered unique index on canonical active barcode. One product can have multiple active barcodes, but at most one active primary barcode.

### 2.3 Product units and conversions
- Supported UnitKind codes are Piece=1, Weight=2, Volume=3, Length=4, Package=5.
- Every active product has exactly one inventory base unit. A draft product may be incomplete until activation.
- Multiple selling units per product are allowed; each sellable unit has its own Pricing record.
- Open-pack behavior is explicit per unit and validated against conversion rules. Fractional quantities are allowed only when unit configuration permits them; maximum quantity precision remains three decimal places.
- `IsWeightBased` may be true only when `UnitKind = Weight`; all other unit kinds reject that combination.
- Deactivation of a ProductUnit is a soft deactivation only: the row and its identity remain available for historical sale/stock references. An inactive unit cannot be selected for new sales; existing transaction snapshots and references remain readable.
- The inventory base unit of an active Product cannot be deactivated. Replacing the base unit requires a separately controlled unit/conversion change; it must not silently rewrite historical quantities.
- Conversion factors are positive decimal(18,6), directional and effective-dated. Do not infer or store inverse conversions automatically.
- Changes to units/conversions that have historical stock or sales impact require controlled effective-dated changes; they must not rewrite historical transaction quantities.



### 2.3.1 Product-unit composite identity

ProductUnits retains ProductUnitId as its Guid primary key and additionally exposes a unique alternate key (ProductId, ProductUnitId). Every dependent row that stores both ProductId and ProductUnitId must use a composite FK to this alternate key; separate single-column FKs are insufficient because they can pair a product with another product's unit. This is required for inventory batches/movements/balances/reservations, stocktake scope, stock transfers, reorder policies, stock-increase requests and any other product-unit dependent records.

### 2.4 Product attributes
- ValueType codes: Text=1, Number=2, Boolean=3, Date=4.
- `ProductAttributes` contains exactly one populated logical typed value group matching the definition's ValueType: `TextValueAr` + `TextValueEn` together for Text, or exactly one of `NumberValue`, `BooleanValue` or `DateValue` for the corresponding non-text type. The two text columns are one logical value group, not two independent typed values.
- Required localized name pairs are NOT NULL. Optional localized pairs (including descriptions and unit labels) require both columns to be NULL or both NOT NULL. `ProductAttributeDefinitions.DescriptionAr` and `DescriptionEn` are optional as a pair.
- Numeric attribute values use decimal(18,6); UnitLabel is metadata, not a conversion engine. Inventory/selling unit conversions remain ProductUnits/Conversions.
- A definition with `ProductCategoryId = null` is global and is available to products in every category.
- A category-scoped definition is automatically inherited by every descendant category at any depth. It is defined once at its owning category; no duplicate definition rows are created for descendants.
- Each descendant category may define additional attributes. These are available to products in that category and its descendants, in addition to all inherited definitions.
- Product attribute validation accepts only global definitions and definitions scoped to the product's category or one of its ancestors. Definitions scoped to unrelated categories or descendant categories are not valid for that product.
- Inheritance applies to attribute definitions only. Attribute values remain specific to each Product and are never copied from a category, parent category, or another Product.
- A product category change must revalidate its existing attribute definitions against the new category ancestry. Do not silently delete attribute values or erase their audit history.
- Category-scoped definitions and their inherited availability remain centrally managed; Branch receives the resulting approved catalogue projection.

### 2.5 Product media
- SQL stores metadata and a protected object-storage key, not image bytes and not arbitrary public URLs.
- Media metadata retains content type, size in bytes, SHA-256 hash, original filename where needed, display order, primary marker and active status.
- Only approved image formats are accepted by the upload service; exact byte-size and dimension limits are configuration constants in the media service and must be set before production rollout.
- One active primary media record per product; media replacement/deactivation does not erase historical audit metadata.

### 2.6 Product requests
- One Branch-originated ProductRequest may contain multiple ProductRequestLines.
- The same request and line GUIDs are retained in the Central review copy.
- Branch request payloads are immutable after submission except through explicit correction/resubmission workflow; Central decisions are append-only.
- Approval of a request does not create or activate a Product automatically. Central creates the Product, assigns the SKU, configures units/barcodes/attributes, and sets branch availability.

### 2.7 Composite products
- Composite products may contain other products as components.
- Direct self-reference and indirect cycles are prohibited.
- Component quantities are positive decimal(18,3), component units must belong to the component product, and composition is effective-dated.
- No arbitrary executable recipe/script is stored. Component issue and actual batch costs are captured at sale time.
- A maximum nesting depth is not imposed as a business rule in this release; the application must validate cycles and enforce a conservative implementation guard against pathological traversal.

### 2.8 Category history
- Category changes are retained through the append-only AuditEntries/AuditChangeDetails mechanism with actor, time, target and before/after category IDs.
- No separate ProductCategoryHistory table is introduced unless reporting requirements later demonstrate a distinct query/performance need.

## 3. Physical constraints and indexes to implement

- Unique `catalog.Products.SKU`.
- Unique `ProductCategories.CategoryCode`, `Brands.BrandCode`, and `Countries.CountryCode`.
- Filtered unique active canonical barcode and filtered unique active primary barcode per product.
- Unique `ProductUnits(ProductId, UnitCode)`; filtered unique inventory base unit per ProductId.
- Unique conversion tuple `(ProductId, FromProductUnitId, ToProductUnitId, EffectiveFromUtc)`.
- Composite FK `(ProductId, ProductUnitId)` for product barcodes where a unit-specific barcode is set; matching alternate key on ProductUnits.
- Composite FK `(ComponentProductId, ComponentProductUnitId)` to ensure the component unit belongs to that product.
- Typed attribute CHECK requires exactly one logical value group: both `TextValueAr` and `TextValueEn`, or one of `NumberValue`, `BooleanValue`, `DateValue`; a half-populated text pair is invalid. The CHECK enforces group exclusivity, while ValueType match is additionally validated in the Application layer because SQL CHECK cannot read another row's definition.
- Optional localized pairs have a pair CHECK requiring both columns NULL or both NOT NULL; required localized pairs are NOT NULL. Exact mappings and lengths are specified by TD-32K.
- Effective-date overlap rules for product/branch availability and unit conversions are enforced transactionally in the Application layer; simple row-local CHECK constraints are insufficient.
- All FKs are Central-local in Central and Branch-local in the projection database. No cross-database FK is created.

## 4. Implementation mapping boundary

- Central owns write models for every catalogue table.
- Branch catalogue projection rows are applied only from authenticated, versioned Central publications. Branch APIs expose no create/update/delete use cases for catalogue master records.
- Product, unit, barcode, attribute and media changes are published as versioned projections. A failed/incomplete projection is not activated.
- The EF Core configuration must explicitly map schema `catalog`, table names, lengths, precision, status CHECK constraints, filtered unique indexes and rowversion.
- Integration tests must cover SKU/barcode uniqueness, barcode leading-zero preservation, base-unit uniqueness, conversion validity, composite cycles, attribute typed-value validation and atomic publication/apply.

## 5. Approval record

The owner delegated detailed design decisions on 2026-11-28. The decisions in this supplement are approved for physical schema mapping. They do not by themselves authorize a partial migration before the complete Central and Branch schema packages are reconciled.


## 10. Approved CategoryCode comparison policy (2026-11-29)

- Preserve the exact CategoryCode representation entered by the user; do not uppercase, lowercase, trim or otherwise rewrite the stored value silently.
- Validate that the submitted value is non-empty and conforms to the category-code format before persistence.
- Duplicate comparison is case-insensitive and accent-sensitive. Thus casing differences do not create distinct codes, while diacritic differences remain distinct.
- Define the stored ProductCategories.CategoryCode column itself with an explicit case-insensitive/accent-sensitive column collation (for example, `Latin1_General_100_CI_AS`), then create a unique index on that column. This is a comparison collation only; SQL Server preserves the original stored character casing. Verify the selected collation on the target SQL Server 2025 instance.
- Application duplicate pre-checks must execute with the same explicit SQL collation (for example, a query using EF.Functions.Collate); do not assume .NET OrdinalIgnoreCase is identical to SQL collation behavior. A pre-check is for usability only; the unique index remains the final concurrency-safe guarantee.
- Do not create an uppercase normalized code column unless a later approved requirement needs one; preserving user-entered casing is the display/storage rule.


## Appendix A — Product catalogue code constraints

Central `catalog.Products.ProductStatus` must have named CHECK `CK_Products_ProductStatus_Code` with `ProductStatus IN (1,2,3)`. Central `catalog.ProductUnits.UnitKind` must have named CHECK `CK_ProductUnits_UnitKind_Code` with `UnitKind IN (1,2,3,4,5)`. The ProductStatus and ProductUnitKind values are explicitly declared in `Central.Domain.ProductCatalog` and must remain numerically aligned with TD-34. The existing `IsWeightBased`/UnitKind semantic rule remains an additional validation; it does not replace the allowlist CHECK.

## Appendix B — Product attribute ValueType code CHECK constraints

The shared persisted `ValueType` catalogue is Text=1, Number=2, Boolean=3, Date=4. Enforce the same allowlist in every database copy that persists these columns:

| Physical field | Required named CHECK | Exact predicate |
|---|---|---|
| `catalog.ProductAttributeDefinitions.ValueType` | `CK_ProductAttributeDefinitions_ValueType_Code` | `ValueType IN (1,2,3,4)` |
| `catalog.ProductAttributes.ValueType` | `CK_ProductAttributes_ValueType_Code` | `ValueType IN (1,2,3,4)` |

The second constraint applies to both Central catalogue authority and Branch read-only catalogue projection. These allowlists are independent of the typed-value-group CHECK: the latter enforces exactly one populated logical value group, while Application validation ensures that the populated group matches the referenced definition's ValueType.


## 11. Owner-approved Product Catalog numeric code assignments — 2026-12-02

The owner approves the following stable, bounded code families for the Product Catalog. Values are local to each family; repeated values across families are intentional.

| Code family | Approved mapping | Physical owner |
|---|---|---|
| ProductBranchAvailabilityStatus | Permitted=1, NotPermitted=2 | Central and Branch projection `catalog.ProductBranchAvailability.AvailabilityStatus` |
| ProductBarcodeType | EAN13=1, EAN8=2, UPCA=3, UPCE=4, ITF14=5, Code128=6, GS1_128=7, QRCode=8, GS1DataMatrix=9 | Central and Branch projection `catalog.ProductBarcodes.BarcodeType` |
| ProductMediaType | Image=1 | Central and Branch projection `catalog.ProductMedia.MediaType` |
| ProductRequestStatus | Submitted=1, UnderReview=2, Approved=3, Rejected=4, ReturnedForCorrection=5 | Branch-origin and Central-copy `catalog.ProductRequests.RequestStatus` |
| ProductRequestDecision | Approve=1, Reject=2, ReturnForCorrection=3 | Central `catalog.ProductRequestDecisions.Decision` |

### 11.1 Required named CHECK constraints

| Physical field | Required named CHECK | Exact predicate |
|---|---|---|
| `catalog.ProductBranchAvailability.AvailabilityStatus` | `CK_ProductBranchAvailability_AvailabilityStatus_Code` | `AvailabilityStatus IN (1,2)` |
| `catalog.ProductBarcodes.BarcodeType` | `CK_ProductBarcodes_BarcodeType_Code` | `BarcodeType IN (1,2,3,4,5,6,7,8,9)` |
| `catalog.ProductMedia.MediaType` | `CK_ProductMedia_MediaType_Code` | `MediaType IN (1)` |
| `catalog.ProductRequests.RequestStatus` | `CK_ProductRequests_RequestStatus_Code` | `RequestStatus IN (1,2,3,4,5)` |
| `catalog.ProductRequestDecisions.Decision` | `CK_ProductRequestDecisions_Decision_Code` | `Decision IN (1,2,3)` |

The ProductRequests CHECK is required in both the Branch-origin table and Central review copy. The other constraints apply to the owning Central table and every Branch projection copy that persists the same field.

### 11.2 Barcode symbology validation contract

- `EAN13`, `EAN8`, `UPCA`, `UPCE`, and `ITF14` identify retail/trade-item GTIN forms; validate the applicable length, permitted representation and GTIN check digit before activation.
- `GS1_128` and `GS1DataMatrix` use GS1 Application Identifier parsing. Validate the applicable GTIN when AI (01) is present; preserve leading zeros and do not treat the full variable GS1 element string as a plain GTIN.
- `Code128` and `QRCode` are general-purpose symbologies. Do not impose GTIN check-digit rules unless the decoded payload is explicitly parsed as a GTIN-bearing format.
- Do not silently normalize away symbology-specific control data. The shared canonicalization rule remains trim surrounding whitespace only; preserve leading zeros.
- This is a closed initial supported list. Adding a symbology requires a separately reviewed numeric-code extension, validator and projection compatibility update.

## 12. Owner-approved ProductMedia metadata mapping — 2026-12-02

The owner approves the following metadata columns on Central `catalog.ProductMedia` and the Branch read-only projection:

| Column | SQL Server type | Null | Contract |
|---|---|---:|---|
| ContentType | nvarchar(100) | No | Verified canonical MIME media type |
| SizeBytes | bigint | No | Actual object size in bytes; must be greater than zero |
| Sha256Hash | binary(32) | No | SHA-256 digest of the exact stored object bytes |
| OriginalFileName | nvarchar(255) | Yes | Original client filename for display/audit only; never a storage path |

`MediaType=Image=1` is the media-category code; `ContentType` identifies the concrete image encoding. The upload pipeline must verify file content/signature against the approved image MIME allowlist rather than trusting the client header or extension. SQL stores metadata and protected object-storage keys, not the image bytes. Object integrity verification compares the digest against the exact stored bytes.

These decisions close the Product Catalog numeric-code and ProductMedia metadata design gaps. They do not define a production upload-size/dimension limit or authorize EF Core mappings, DDL, migrations, DbContexts or deployment; those remain part of the complete physical-schema and implementation gates.

## 13. Product-unit conversions and composite-product component physical mappings — 2026-12-03

The following Central-owned tables are projected read-only to Branch databases. Central and Branch each enforce local keys/FKs; no cross-database FK is created. Branch projections preserve the Central GUIDs and are not editable catalogue authorities.

### 13.1 `catalog.ProductUnitConversions`

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ProductUnitConversionId | uniqueidentifier | No | PK; Guid preserved in Branch projection |
| ProductId | uniqueidentifier | No | Local FK → catalog.Products |
| FromProductUnitId | uniqueidentifier | No | Composite local FK (ProductId, FromProductUnitId) → catalog.ProductUnits(ProductId, ProductUnitId) |
| ToProductUnitId | uniqueidentifier | No | Composite local FK (ProductId, ToProductUnitId) → catalog.ProductUnits(ProductId, ProductUnitId) |
| ConversionFactor | decimal(18,6) | No | Positive directional multiplier from From unit to To unit |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end |
| IsActive | bit | No | Current use flag |
| RowVersion | rowversion | No | Local concurrency token |

Enforce `CK_ProductUnitConversions_ConversionFactor_Positive` (`ConversionFactor > 0`), `CK_ProductUnitConversions_DifferentUnits` (`FromProductUnitId <> ToProductUnitId`) and `CK_ProductUnitConversions_EffectivePeriod_Valid` (`EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc`). Add a unique index on (ProductId, FromProductUnitId, ToProductUnitId, EffectiveFromUtc). Overlapping effective periods for the same Product/from/to direction are rejected transactionally; do not infer or automatically store inverse conversions. ConversionFactor remains decimal(18,6), while business quantities remain decimal(18,3).

### 13.2 `catalog.CompositeProductComponents`

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CompositeProductComponentId | uniqueidentifier | No | PK; Guid preserved in Branch projection |
| CompositeProductId | uniqueidentifier | No | Local FK → catalog.Products |
| ComponentProductId | uniqueidentifier | No | Local FK → catalog.Products |
| ComponentProductUnitId | uniqueidentifier | No | Composite local FK (ComponentProductId, ComponentProductUnitId) → catalog.ProductUnits(ProductId, ProductUnitId) |
| ComponentQuantity | decimal(18,3) | No | Positive quantity for one composite unit |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end |
| IsActive | bit | No | Current composition status |
| RowVersion | rowversion | No | Local concurrency token |

Enforce `CK_CompositeProductComponents_DifferentProducts` (`CompositeProductId <> ComponentProductId`), `CK_CompositeProductComponents_ComponentQuantity_Positive` (`ComponentQuantity > 0`) and `CK_CompositeProductComponents_EffectivePeriod_Valid` (`EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc`). Add a unique index on (CompositeProductId, ComponentProductId, ComponentProductUnitId, EffectiveFromUtc). Application/domain validation must prevent direct and indirect component cycles; apply a conservative traversal guard against pathological depth. Component costs are calculated from the actual component batches issued at sale time and are snapshotted on the sale; the composite product retains one total selling price through Pricing.

## 14. Explicit local FK delete behavior — Product Catalog

All Product Catalog foreign keys listed below use SQL Server `ON DELETE NO ACTION`; EF Core must configure `DeleteBehavior.NoAction` explicitly. Do not rely on required-relationship cascade conventions. The same rule applies independently to Central authoritative rows and their Branch-local read-only catalogue projections wherever both ends of the relationship are persisted in that database.

| Principal | Dependent | Dependent FK column(s) | Database scope | Delete action |
|---|---|---|---|---|
| catalog.ProductCategories | catalog.ProductCategories | ParentCategoryId (nullable self-reference) | Central and Branch projection | NO ACTION |
| catalog.ProductCategories | catalog.Products | ProductCategoryId | Central and Branch projection | NO ACTION |
| catalog.Brands | catalog.Products | BrandId (nullable) | Central and Branch projection | NO ACTION |
| catalog.Countries | catalog.Products | CountryOfOriginId (nullable) | Central and Branch projection | NO ACTION |
| catalog.Products | catalog.ProductBranchAvailability | ProductId | Central and Branch projection | NO ACTION |
| org.Branches | catalog.ProductBranchAvailability | BranchId | Central only | NO ACTION |
| catalog.Products | catalog.ProductBarcodes | ProductId | Central and Branch projection | NO ACTION |
| catalog.ProductUnits | catalog.ProductBarcodes | (ProductId, ProductUnitId), optional composite FK | Central and Branch projection | NO ACTION |
| catalog.Products | catalog.ProductUnits | ProductId | Central and Branch projection | NO ACTION |
| catalog.Products | catalog.ProductUnitConversions | ProductId | Central and Branch projection | NO ACTION |
| catalog.ProductUnits | catalog.ProductUnitConversions | (ProductId, FromProductUnitId) to (ProductId, ProductUnitId) | Central and Branch projection | NO ACTION |
| catalog.ProductUnits | catalog.ProductUnitConversions | (ProductId, ToProductUnitId) to (ProductId, ProductUnitId) | Central and Branch projection | NO ACTION |
| catalog.Products | catalog.CompositeProductComponents | CompositeProductId | Central and Branch projection | NO ACTION |
| catalog.Products | catalog.CompositeProductComponents | ComponentProductId | Central and Branch projection | NO ACTION |
| catalog.ProductUnits | catalog.CompositeProductComponents | (ComponentProductId, ComponentProductUnitId) to (ProductId, ProductUnitId) | Central and Branch projection | NO ACTION |
| catalog.ProductCategories | catalog.ProductAttributeDefinitions | ProductCategoryId (nullable; global definitions have NULL) | Central and Branch projection | NO ACTION |
| catalog.Products | catalog.ProductAttributes | ProductId | Central and Branch projection | NO ACTION |
| catalog.ProductAttributeDefinitions | catalog.ProductAttributes | ProductAttributeDefinitionId | Central and Branch projection | NO ACTION |
| catalog.Products | catalog.ProductMedia | ProductId | Central and Branch projection | NO ACTION |
| catalog.ProductRequests | catalog.ProductRequestLines | ProductRequestId | Branch origin and Central copy | NO ACTION |
| catalog.ProductRequests | catalog.ProductRequestDecisions | ProductRequestId | Central only | NO ACTION |
| org.Branches | catalog.ProductRequests | SourceBranchId | Central received copy only | NO ACTION |
| org.Employees | catalog.ProductRequests | RequestedByEmployeeId, where the Central received-copy FK is configured | Central received copy only | NO ACTION |
| catalog.ProductCategories | catalog.ProductRequestLines | ProposedCategoryId (nullable proposal reference) | Central received copy only | NO ACTION |
| auth.Users | catalog.ProductCategories | CreatedByUserId, UpdatedByUserId | Central only | NO ACTION |
| auth.Users | catalog.Products | CreatedByUserId, UpdatedByUserId, DeactivatedByUserId | Central only | NO ACTION |
| auth.Users | catalog.ProductBranchAvailability | UpdatedByUserId | Central only | NO ACTION |
| auth.Users | catalog.ProductBarcodes | CreatedByUserId | Central only | NO ACTION |
| auth.Users | catalog.ProductMedia | CreatedByUserId | Central only | NO ACTION |
| auth.Users | catalog.ProductRequestDecisions | DecidedByUserId | Central only | NO ACTION |

The ProductRequests Branch-origin row retains Central Branch/Employee/Category identifiers as correlation or proposal GUIDs; they are not cross-database FKs. The Central received copy may enforce its local Branch, Employee and proposed-category references as specified by TD-14. All relationships remain local to their owning database.

Catalog actor fields (`CreatedByUserId`, `UpdatedByUserId`, `DeactivatedByUserId`, `DecidedByUserId`) are Central-local NO ACTION FKs to `auth.Users(UserId)` on the authoritative Central rows. Branch read-only catalogue projections carry the originating Central actor GUID as correlation data with no local FK, because Branch has no local Identity store (F-42-01, owner-approved 2026-12-09). This physical-design clarification does not authorize EF mappings, DbContexts, DDL or migrations.

Referenced catalogue masters are deactivated or versioned, not physically deleted. Historical barcode, unit, attribute, media and request evidence must remain readable. No cascade path is introduced across Central/Branch boundaries. This is a physical-design clarification only; it does not authorize EF mappings, DbContexts, DDL or migrations.

## 15. Product request proposal payload format/version/size contract — 2026-12-08

`catalog.ProductRequestLines.ProposedAdditionalInfo` is designated JSON (TD-26 §5). It is an optional version-1 JSON document: a JSON object with integer `schemaVersion = 1` and a `proposal` object carrying the proposed product fields. The Application Layer validates the stored bytes against the strict `product-request-proposal/v1` schema at Central before a proposal decision is recorded; malformed JSON, an unsupported `schemaVersion` or unknown properties are rejected at ingress. The payload is data only: never executable code, SQL or an arbitrary expression. TD-16 §3.11 records the same contract.

### 15.1 Exact SQL Server 2025 CHECK predicates

| Table | Named CHECK | Exact predicate |
|---|---|---|
| `catalog.ProductRequestLines` | `CK_ProductRequestLines_ProposedAdditionalInfo_Json` | `ProposedAdditionalInfo IS NULL OR ISJSON(ProposedAdditionalInfo, OBJECT) = 1` |
| `catalog.ProductRequestLines` | `CK_ProductRequestLines_ProposedAdditionalInfo_Size` | `ProposedAdditionalInfo IS NULL OR DATALENGTH(ProposedAdditionalInfo) <= 16384` |

### 15.2 Validation, versioning and size contract

- Serialization: the Application serializes the proposal as a JSON OBJECT with deterministic key ordering before persistence; SQL `ISJSON(..., OBJECT)` is the database-level validity guard.
- Schema version: carried inside the envelope as integer `schemaVersion = 1`; no version column is added. Persisting a future version requires an explicitly supported `product-request-proposal/vN` Application validator first.
- Maximum size: 16,384 bytes measured with `DATALENGTH`, the established business-payload cap class shared with the Procurement `TermsPayload` contract. Oversized proposals are rejected at ingress by the Application; the size CHECK is the database-level guard.
- Rejection behavior: a proposal failing JSON validity, version or size validation is not written; a violating write that still reaches SQL Server aborts on the named CHECK.
- This section is a design contract only; it introduces no column, table, DDL, EF Core mapping or migration.

## 16. Product Catalog row-local and localized-pair CHECK declarations — 2026-12-08

This section assigns deterministic `CK_{Table}_{Rule}` names (TD-26 §2) to the remaining Product Catalog row-local predicates and to every optional localized pair required by TD-32K §8, closing TD-42 F-42-02 at design level. Each named CHECK applies to the Central catalogue authority and to every database copy that persists the same columns — the Branch read-only projection for master tables, and both the Branch-originating request copy and the Central review copy for `ProductRequestLines`. Named code allowlists and the TD-32B §13 conversion/component checks remain unchanged.

### 16.1 Row-local CHECK constraints

| Physical scope | Required named CHECK | Exact predicate |
|---|---|---|
| Central + Branch projection | `CK_ProductCategories_DisplayOrder_NonNegative` | `DisplayOrder >= 0` |
| Central + Branch projection | `CK_ProductCategories_DifferentParent` | `ParentCategoryId <> ProductCategoryId` |
| Central + Branch projection | `CK_ProductBranchAvailability_EffectivePeriod_Valid` | `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc` |
| Central + Branch projection | `CK_ProductUnits_QuantityPrecision_Valid` | `QuantityPrecision BETWEEN 0 AND 3` |
| Central + Branch projection | `CK_ProductAttributeDefinitions_DisplayOrder_NonNegative` | `DisplayOrder >= 0` |
| Central + Branch projection | `CK_ProductAttributes_DisplayOrder_NonNegative` | `DisplayOrder >= 0` |
| Central + Branch projection | `CK_ProductAttributes_ValueGroup_ExactlyOne` | `(TextValueAr IS NOT NULL AND TextValueEn IS NOT NULL AND NumberValue IS NULL AND BooleanValue IS NULL AND DateValue IS NULL) OR (TextValueAr IS NULL AND TextValueEn IS NULL AND NumberValue IS NOT NULL AND BooleanValue IS NULL AND DateValue IS NULL) OR (TextValueAr IS NULL AND TextValueEn IS NULL AND NumberValue IS NULL AND BooleanValue IS NOT NULL AND DateValue IS NULL) OR (TextValueAr IS NULL AND TextValueEn IS NULL AND NumberValue IS NULL AND BooleanValue IS NULL AND DateValue IS NOT NULL)` |
| Central + Branch projection | `CK_ProductMedia_SizeBytes_Positive` | `SizeBytes > 0` |

The `ParentCategoryId <> ProductCategoryId` predicate relies on standard SQL CHECK semantics: a NULL parent (root category) evaluates to UNKNOWN and passes, while a self-reference evaluates to FALSE and is rejected. `CK_ProductAttributes_ValueGroup_ExactlyOne` treats the two text columns as one logical group and therefore also enforces the bilingual text pair; its Application companion only checks that the populated group matches the referenced definition's `ValueType`, which a SQL CHECK cannot do across rows.

### 16.2 Localized-pair CHECK constraints

Optional localized pairs use the pair predicate `(Ar IS NULL AND En IS NULL) OR (Ar IS NOT NULL AND En IS NOT NULL)`:

| Physical scope | Required named CHECK | Paired columns |
|---|---|---|
| Central + Branch projection | `CK_ProductCategories_Description_Pair` | `DescriptionAr`, `DescriptionEn` |
| Central + Branch projection | `CK_Brands_Description_Pair` | `DescriptionAr`, `DescriptionEn` |
| Central + Branch projection | `CK_Products_Description_Pair` | `DescriptionAr`, `DescriptionEn` |
| Central + Branch projection | `CK_ProductAttributeDefinitions_Description_Pair` | `DescriptionAr`, `DescriptionEn` |
| Central + Branch projection | `CK_ProductAttributeDefinitions_UnitLabel_Pair` | `UnitLabelAr`, `UnitLabelEn` |
| Central + Branch projection | `CK_ProductMedia_AltText_Pair` | `AltTextAr`, `AltTextEn` |
| Branch-origin request copy + Central review copy | `CK_ProductRequestLines_ProposedDescription_Pair` | `ProposedDescriptionAr`, `ProposedDescriptionEn` |
| Branch-origin request copy + Central review copy | `CK_ProductRequestLines_ProposedBrandName_Pair` | `ProposedBrandNameAr`, `ProposedBrandNameEn` |
| Branch-origin request copy + Central review copy | `CK_ProductRequestLines_ProposedUnitDescription_Pair` | `ProposedUnitDescriptionAr`, `ProposedUnitDescriptionEn` |

Required localized pairs (`NameAr`/`NameEn`, `UnitNameAr`/`UnitNameEn`, `ProposedNameAr`/`ProposedNameEn`) are enforced as NOT NULL at the database level and need no pair CHECK. The `ProductAttributes` text pair is covered by `CK_ProductAttributes_ValueGroup_ExactlyOne` in §16.1 and is deliberately not duplicated.

### 16.3 Validation boundary

Category-cycle prevention, effective-period overlap for the same ProductId + BranchId, exactly-one-base-unit activation, category inheritance/ancestry validation, whitespace-only rejection and definition-ValueType matching remain Application/Domain and transaction contracts; a row-local CHECK cannot inspect another row. **SQL Server 2025 evidence:** all 17 named row-local/localized-pair CHECK contracts for F-42-02 were verified on Central and Branch isolated contract databases in PR #313 (positive/negative cases and enabled/trusted metadata). This does not prove production DDL deployment or authorize EF Core/migrations.
