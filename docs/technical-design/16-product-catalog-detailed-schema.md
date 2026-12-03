# TD-16 — Detailed Logical Schema: Product Catalog

**Version:** 0.3  
**Status:** Approved by owner (2026-11-28)  
**Date:** 2026-11-07  
**Scope:** Central product catalogue, categories, brands, origin countries, SKU, barcodes, selling units, conversions, composite definitions, product information/media, branch availability and branch product requests.  
**Depends on:** Approved BRS Unit 02 and decisions PDI-01–PDI-04, UNT-01–UNT-03, BAR-01–BAR-03, PRD-STATUS-01/02, TD-02, TD-03, TD-04, TD-13 and TD-14.

> This is a table-level schema proposal, not executable DDL, EF Core code or a migration. Product pricing remains owned by Pricing & Promotions and is specified separately. No business rule is changed here.
>
> Bilingual fields follow TD-32K and map to the approved `LocalizedString` contract. Physical columns use paired Arabic/English names; old single-language columns are not retained.

## 1. Shared conventions

- Every PK is application-generated UUID v4 (`Guid` / SQL Server `uniqueidentifier`); no integer identity PK.
- All local FKs are `uniqueidentifier` and reference a table in the same database only.
- Central catalogue tables are authoritative; Branch copies are read-only approved projections.
- UTC instants use `datetime2(3)`; calendar-only values use `date`.
- Quantities use `decimal`, never floating-point. Product sale quantity precision is at most three decimal places as approved.
- Mutable central master rows use `rowversion` for optimistic concurrency.
- Deactivation preserves historical references. Do not cascade-delete product master, units, barcodes, attributes, or media metadata after use.
- Product descriptive changes do not rewrite invoice, stock movement, or order snapshots.

## 2. Placement

| Table | Central DB | Each Branch DB |
|---|---|---|
| `catalog.ProductCategories` | Authoritative | Read-only projection |
| `catalog.Brands` | Authoritative | Read-only projection |
| `catalog.Countries` | Authoritative | Read-only projection |
| `catalog.Products` | Authoritative | Read-only projection |
| `catalog.ProductBranchAvailability` | Authoritative | Read-only projection |
| `catalog.ProductBarcodes` | Authoritative | Read-only projection |
| `catalog.ProductUnits` | Authoritative | Read-only projection |
| `catalog.ProductUnitConversions` | Authoritative | Read-only projection |
| `catalog.CompositeProductComponents` | Authoritative | Read-only projection |
| `catalog.ProductAttributeDefinitions` | Authoritative | Read-only projection |
| `catalog.ProductAttributes` | Authoritative | Read-only projection |
| `catalog.ProductMedia` | Authoritative | Read-only projection/media references |
| `catalog.ProductRequests` and `catalog.ProductRequestLines` | Central review copy | Branch-originating request copy |
| `catalog.ProductRequestDecisions` | Authoritative | No |

A request submitted from a Branch is durably recorded with a stable request GUID at its origin and synchronized to Central. The Central copy owns the decision. The two copies are correlated by GUID; there is no cross-database FK.

## 3. Table specifications

### 3.1 `catalog.ProductCategories` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ProductCategoryId | uniqueidentifier | No | PK; UUID v4 |
| ParentCategoryId | uniqueidentifier | Yes | Self-FK → ProductCategories |
| CategoryCode | nvarchar(50) | No | Non-empty valid code; preserve submitted text/casing exactly without trimming or normalization; compare case-insensitively and accent-sensitively using the approved column collation in TD-32B §10. |
| NameAr | nvarchar(150) | No | Arabic category name |
| NameEn | nvarchar(150) | No | English category name |
| DescriptionAr | nvarchar(500) | Yes | Optional Arabic description; paired with DescriptionEn |
| DescriptionEn | nvarchar(500) | Yes | Optional English description; paired with DescriptionAr |
| DisplayOrder | int | No | Default 0; non-negative |
| IsActive | bit | No | Deactivation only |
| CreatedAtUtc | datetime2(3) | No | UTC |
| CreatedByUserId | uniqueidentifier | No | Central actor reference |
| UpdatedAtUtc | datetime2(3) | Yes | UTC |
| UpdatedByUserId | uniqueidentifier | Yes | Central actor reference |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- PK clustered on ProductCategoryId.
- Unique index on CategoryCode using the approved case-insensitive/accent-sensitive comparison collation; preserve the original stored text exactly. See TD-32B §10.
- FK ParentCategoryId → ProductCategories; restrict delete.
- Check DisplayOrder >= 0 and ParentCategoryId <> ProductCategoryId.
- Prevent category cycles in the application/domain validation; a simple self-FK alone cannot prevent deeper cycles.
- Deactivate categories; do not delete categories used by products or historical transactions.

### 3.2 `catalog.Brands` and `catalog.Countries` — Central

**`catalog.Brands`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| BrandId | uniqueidentifier | No | PK; UUID v4 |
| BrandCode | nvarchar(50) | No | Unique stable code |
| NameAr | nvarchar(150) | No | Arabic brand name |
| NameEn | nvarchar(150) | No | English brand name |
| DescriptionAr | nvarchar(500) | Yes | Optional Arabic description; paired with DescriptionEn |
| DescriptionEn | nvarchar(500) | Yes | Optional English description; paired with DescriptionAr |
| IsActive | bit | No | Deactivation only |
| CreatedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**`catalog.Countries`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CountryId | uniqueidentifier | No | PK; UUID v4 |
| CountryCode | char(2) | No | Unique ISO 3166-1 alpha-2 code |
| NameAr | nvarchar(100) | No | Arabic country display name |
| NameEn | nvarchar(100) | No | English country display name |
| IsActive | bit | No | Reference status |

**Constraints and indexes**
- Unique BrandCode and CountryCode.
- Product brand and country-of-origin references are optional; absence must be supported.
- Countries are reference data and are not physically deleted after use.

### 3.3 `catalog.Products` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ProductId | uniqueidentifier | No | PK; UUID v4 |
| SKU | nvarchar(60) | No | Globally unique; reject empty values and any whitespace; preserve submitted text exactly without trimming/normalization and compare case-insensitively using the approved explicit SQL collation in TD-32B §2.1; distinct size/type is a distinct product/SKU |
| NameAr | nvarchar(200) | No | Arabic product name |
| NameEn | nvarchar(200) | No | English product name |
| DescriptionAr | nvarchar(2000) | Yes | Optional Arabic display description; paired with DescriptionEn |
| DescriptionEn | nvarchar(2000) | Yes | Optional English display description; paired with DescriptionAr |
| ProductCategoryId | uniqueidentifier | No | FK → ProductCategories |
| BrandId | uniqueidentifier | Yes | FK → Brands |
| CountryOfOriginId | uniqueidentifier | Yes | FK → Countries |
| ProductStatus | tinyint | No | Draft / Active / Inactive; stable constants |
| RequiresExpiryTracking | bit | No | Determines expiry tracking and FEFO policy applicability |
| CreatedAtUtc | datetime2(3) | No | UTC |
| CreatedByUserId | uniqueidentifier | No | Central actor reference |
| UpdatedAtUtc | datetime2(3) | Yes | UTC |
| UpdatedByUserId | uniqueidentifier | Yes | Central actor reference |
| DeactivatedAtUtc | datetime2(3) | Yes | UTC |
| DeactivatedByUserId | uniqueidentifier | Yes | Central actor reference |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- PK clustered on ProductId; globally unique index on SKU using the approved case-insensitive comparison collation; preserve the original stored SKU text exactly.
- FKs to category, brand and country; restrict delete.
- Check ProductStatus is a defined value.
- An inactive product cannot be used for new sale, purchase or order operations; historical references remain valid.
- Product name/description edits do not change SKU or historical transaction snapshots.
- Do not add a weighted-average cost field to Products; cost is retained per received batch and issued batch.

### 3.4 `catalog.ProductBranchAvailability` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ProductBranchAvailabilityId | uniqueidentifier | No | PK; UUID v4 |
| ProductId | uniqueidentifier | No | FK → Products |
| BranchId | uniqueidentifier | No | FK → org.Branches |
| AvailabilityStatus | tinyint | No | Permitted=1 / NotPermitted=2; stable code family |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end |
| UpdatedAtUtc | datetime2(3) | No | UTC |
| UpdatedByUserId | uniqueidentifier | No | Central actor reference |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Unique ProductId + BranchId + EffectiveFromUtc.
- Named CHECK `CK_ProductBranchAvailability_AvailabilityStatus_Code`: `AvailabilityStatus IN (1,2)`.
- FKs to Products and Central org.Branches; restrict delete.
- Check EffectiveToUtc is null or later than EffectiveFromUtc.
- A filtered unique index or equivalent temporal validation must prevent overlapping active effective periods for the same ProductId + BranchId.
- Branch receives the approved versioned projection and cannot change availability.

### 3.5 `catalog.ProductBarcodes` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ProductBarcodeId | uniqueidentifier | No | PK; UUID v4 |
| ProductId | uniqueidentifier | No | FK → Products |
| ProductUnitId | uniqueidentifier | Yes | Optional FK → ProductUnits when barcode identifies a particular selling/package unit |
| BarcodeValue | nvarchar(64) | No | Canonical normalized barcode value |
| BarcodeType | tinyint | No | EAN13=1, EAN8=2, UPCA=3, UPCE=4, ITF14=5, Code128=6, GS1_128=7, QRCode=8, GS1DataMatrix=9; stable symbology code |
| IsPrimary | bit | No | At most one active primary barcode per product |
| IsActive | bit | No | Deactivation preserves history |
| CreatedAtUtc | datetime2(3) | No | UTC |
| CreatedByUserId | uniqueidentifier | No | Central actor reference |
| DeactivatedAtUtc | datetime2(3) | Yes | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Named CHECK `CK_ProductBarcodes_BarcodeType_Code`: `BarcodeType IN (1,2,3,4,5,6,7,8,9)`.
- Unique filtered index on BarcodeValue where IsActive = 1. This prevents the same active barcode being assigned to more than one active product.
- Unique filtered index on ProductId where IsPrimary = 1 and IsActive = 1.
- Optional composite FK (ProductId, ProductUnitId) to ensure the selected unit belongs to the same product; implement an alternate unique key on ProductUnits.
- Barcode is optional at product level; products without barcodes remain searchable by SKU/name.
- Trim surrounding barcode whitespace only; never remove leading zeros. Apply symbology-specific validation and GTIN length/check-digit validation where applicable before uniqueness checks. Manual entry and scanned input use the same validation path.

### 3.6 `catalog.ProductUnits` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ProductUnitId | uniqueidentifier | No | PK; UUID v4 |
| ProductId | uniqueidentifier | No | FK → Products |
| UnitCode | nvarchar(30) | No | Unique within Product |
| UnitNameAr | nvarchar(80) | No | Arabic unit display name |
| UnitNameEn | nvarchar(80) | No | English unit display name |
| UnitKind | tinyint | No | Piece=1, Weight=2, Volume=3, Length=4, Package=5; stable codes |
| IsInventoryBaseUnit | bit | No | Exactly one base unit per active product |
| IsSellable | bit | No | Whether POS/site may sell in this unit |
| IsOpenPackAllowed | bit | No | Approved open-pack capability for this unit |
| IsWeightBased | bit | No | Supports fractional weight quantities; may be true only when UnitKind=Weight |
| QuantityPrecision | tinyint | No | 0–3 decimal places; max 3 as approved |
| IsActive | bit | No | Soft deactivation only; preserve historical references; inactive units cannot be selected for new sales |
| CreatedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Unique ProductId + UnitCode.
- Unique alternate key on (ProductId, ProductUnitId), retained alongside the ProductUnitId PK, so dependent composite FKs prove the unit belongs to the referenced product.
- Unique filtered index on ProductId where IsInventoryBaseUnit = 1; domain validation ensures at least one base unit before product activation. The base unit of an active product cannot be deactivated; replace it only through a controlled unit/conversion change.
- Check QuantityPrecision between 0 and 3.
- Check open-pack/weight flags are compatible with the selected unit configuration; exact allowed combinations are validated in the domain model.
- Product unit prices are not stored here; Pricing owns price history per ProductId + ProductUnitId.
- Fractional quantities are accepted only where the unit configuration permits them.

### 3.7 `catalog.ProductUnitConversions` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ProductUnitConversionId | uniqueidentifier | No | PK; UUID v4 |
| ProductId | uniqueidentifier | No | FK → Products |
| FromProductUnitId | uniqueidentifier | No | FK → ProductUnits for this Product |
| ToProductUnitId | uniqueidentifier | No | FK → ProductUnits for this Product |
| ConversionFactor | decimal(18,6) | No | Positive multiplier from From unit to To unit |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end |
| IsActive | bit | No | Current use flag |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Composite FKs ensure both FromProductUnitId and ToProductUnitId belong to ProductId through the ProductUnits alternate key (ProductId, ProductUnitId).
- Check ConversionFactor > 0 and FromProductUnitId <> ToProductUnitId.
- Unique ProductId + FromProductUnitId + ToProductUnitId + EffectiveFromUtc.
- Conversion direction is explicit; do not silently assume the inverse factor is always stored.
- Effective-date overlap for the same ProductId/FromProductUnitId/ToProductUnitId is rejected transactionally by the Application layer; a row-local CHECK is insufficient.
- Internal conversion calculations preserve precision and apply the approved quantity rounding policy only at the defined business boundary.

### 3.8 `catalog.CompositeProductComponents` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CompositeProductComponentId | uniqueidentifier | No | PK; UUID v4 |
| CompositeProductId | uniqueidentifier | No | FK → Products |
| ComponentProductId | uniqueidentifier | No | FK → Products |
| ComponentProductUnitId | uniqueidentifier | No | FK → ProductUnits belonging to ComponentProductId |
| ComponentQuantity | decimal(18,3) | No | Positive quantity required for one composite unit |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end |
| IsActive | bit | No | Current composition status |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- CompositeProductId must differ from ComponentProductId.
- Composite FK (ComponentProductId, ComponentProductUnitId) ensures the unit belongs to the component product.
- Check ComponentQuantity > 0.
- Unique CompositeProductId + ComponentProductId + ComponentProductUnitId + EffectiveFromUtc.
- Application validation prevents direct and indirect component cycles. No business maximum nesting depth is imposed in this release; the implementation must apply a conservative traversal guard against pathological depth, as required by TD-32B §2.7.
- The composite product has one total selling price through Pricing; component costs are calculated from the actual component batches issued during sale and stored with the sale.

### 3.9 `catalog.ProductAttributeDefinitions` and `catalog.ProductAttributes` — Central

**`catalog.ProductAttributeDefinitions`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ProductAttributeDefinitionId | uniqueidentifier | No | PK; UUID v4 |
| AttributeCode | nvarchar(80) | No | Unique stable code |
| NameAr | nvarchar(120) | No | Arabic display label |
| NameEn | nvarchar(120) | No | English display label |
| DescriptionAr | nvarchar(500) | Yes | Optional Arabic description; paired with DescriptionEn |
| DescriptionEn | nvarchar(500) | Yes | Optional English description; paired with DescriptionAr |
| ValueType | tinyint | No | Text / Number / Boolean / Date; stable constants |
| UnitLabelAr | nvarchar(40) | Yes | Optional Arabic display unit label; paired with UnitLabelEn |
| UnitLabelEn | nvarchar(40) | Yes | Optional English display unit label; paired with UnitLabelAr |
| ProductCategoryId | uniqueidentifier | Yes | Optional category scope FK |
| IsSearchable | bit | No | Whether the attribute participates in approved search/filtering |
| IsVisibleOnStore | bit | No | Whether shown in product details |
| DisplayOrder | int | No | Non-negative display order |
| IsActive | bit | No | Deactivation only |
| RowVersion | rowversion | No | Concurrency token |

**`catalog.ProductAttributes`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ProductAttributeId | uniqueidentifier | No | PK; UUID v4 |
| ProductId | uniqueidentifier | No | FK → Products |
| ProductAttributeDefinitionId | uniqueidentifier | No | FK → ProductAttributeDefinitions |
| ValueType | tinyint | No | Persisted Text=1, Number=2, Boolean=3, Date=4; must match the referenced definition ValueType, with the allowlist CHECK defined in TD-32B §5 / TD-34 |
| TextValueAr | nvarchar(2000) | Yes | Arabic text value; populated together with TextValueEn for Text ValueType |
| TextValueEn | nvarchar(2000) | Yes | English text value; populated together with TextValueAr for Text ValueType |
| NumberValue | decimal(18,6) | Yes | Used for numeric attributes/measurements |
| BooleanValue | bit | Yes | Used for boolean attributes |
| DateValue | date | Yes | Used for date attributes |
| DisplayOrder | int | No | Non-negative order for this product |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Unique AttributeCode.
- Unique ProductId + ProductAttributeDefinitionId.
- CHECK ValueType IN (1,2,3,4); Application validation also requires ProductAttributes.ValueType to equal the referenced ProductAttributeDefinitions.ValueType.
- Check that exactly one logical typed value group is populated: the pair (TextValueAr, TextValueEn), NumberValue, BooleanValue or DateValue. For Text, both language columns are populated together; the other three groups remain null.
- Application validation additionally confirms that the populated logical group matches the referenced definition ValueType; SQL CHECK cannot inspect another row.
- A definition with ProductCategoryId = null is global and is available to products in every category.
- A category-scoped definition is available to products assigned to its specified category and to products assigned to any descendant category at any depth. Category inheritance is automatic; the definition is stored once at the category where it is defined and is not copied to descendants.
- A descendant category may define additional attributes of its own. Those definitions are available to products in that category and its descendants, without replacing or duplicating inherited definitions.
- When validating a product attribute, accept a global definition or a category-scoped definition whose category is the product's category or one of its ancestors. Reject definitions scoped to unrelated categories or descendants.
- Category changes must revalidate the product's existing attribute definitions against the new category ancestry. Do not silently delete attribute values or erase their audit history.
- Supports optional ingredients, nutritional values, warnings, weight, size and measurements without hardcoding every product-specific field into Products.
- Attribute values are product-specific; category inheritance makes definitions available, not values.
- Attribute values are not a replacement for ProductUnits or inventory conversion rules.

### 3.10 `catalog.ProductMedia` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ProductMediaId | uniqueidentifier | No | PK; UUID v4 |
| ProductId | uniqueidentifier | No | FK → Products |
| StorageKey | nvarchar(500) | No | Protected storage/object key; not a public arbitrary URL |
| MediaType | tinyint | No | Image=1; stable media category code |
| ContentType | nvarchar(100) | No | Verified canonical MIME media type, e.g. image/jpeg |
| SizeBytes | bigint | No | Actual stored object size in bytes; greater than zero |
| Sha256Hash | binary(32) | No | SHA-256 digest of the exact stored object bytes |
| OriginalFileName | nvarchar(255) | Yes | Original client filename for display/audit only; never used as a storage path |
| AltTextAr | nvarchar(300) | Yes | Optional Arabic accessible description; paired with AltTextEn |
| AltTextEn | nvarchar(300) | Yes | Optional English accessible description; paired with AltTextAr |
| DisplayOrder | int | No | Non-negative order |
| IsPrimary | bit | No | At most one active primary image per product |
| IsActive | bit | No | Deactivation only |
| CreatedAtUtc | datetime2(3) | No | UTC |
| CreatedByUserId | uniqueidentifier | No | Central actor reference |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Named CHECK `CK_ProductMedia_MediaType_Code`: `MediaType IN (1)`.
- CHECK `SizeBytes > 0`; `Sha256Hash` is fixed at 32 bytes by `binary(32)`.
- Application upload validation verifies the actual file signature/content against the approved image MIME allowlist; do not trust the client-supplied ContentType or filename extension.
- FK Product; restrict delete.
- Unique filtered index on ProductId where IsPrimary = 1 and IsActive = 1.
- Multiple images per product are supported.
- Store image bytes in managed file/object storage; SQL stores verified metadata and protected references.
- Only Central Administration manages product media.

### 3.11 `catalog.ProductRequests`, `catalog.ProductRequestLines` and `catalog.ProductRequestDecisions`

**`catalog.ProductRequests`** — same logical request GUID is persisted at Branch origin and in Central after receipt.

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ProductRequestId | uniqueidentifier | No | PK; UUID v4 generated at origin and preserved centrally |
| SourceBranchId | uniqueidentifier | No | Branch identity; FK only in Central copy to org.Branches |
| RequestedByEmployeeId | uniqueidentifier | No | Employee GUID; Central copy may FK to org.Employees, Branch copy has no cross-db FK |
| SubmittedAtUtc | datetime2(3) | No | UTC |
| RequestStatus | tinyint | No | Submitted=1, UnderReview=2, Approved=3, Rejected=4, ReturnedForCorrection=5 |
| RequestReason | nvarchar(500) | Yes | Reason |
| ReceivedAtCentralUtc | datetime2(3) | Yes | Central receipt time; null in Branch origin copy |
| RowVersion | rowversion | No | Concurrency token |

**`catalog.ProductRequestLines`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ProductRequestLineId | uniqueidentifier | No | PK; UUID v4 |
| ProductRequestId | uniqueidentifier | No | FK to local ProductRequests copy |
| ProposedSKU | nvarchar(60) | Yes | Optional proposed SKU; Central validates uniqueness |
| ProposedNameAr | nvarchar(200) | No | Proposed Arabic product name |
| ProposedNameEn | nvarchar(200) | No | Proposed English product name |
| ProposedDescriptionAr | nvarchar(2000) | Yes | Optional Arabic proposed description; paired with ProposedDescriptionEn |
| ProposedDescriptionEn | nvarchar(2000) | Yes | Optional English proposed description; paired with ProposedDescriptionAr |
| ProposedCategoryId | uniqueidentifier | Yes | Central category reference; no FK at Branch origin |
| ProposedBrandNameAr | nvarchar(150) | Yes | Optional proposed Arabic brand name; paired with ProposedBrandNameEn |
| ProposedBrandNameEn | nvarchar(150) | Yes | Optional proposed English brand name; paired with ProposedBrandNameAr |
| ProposedCountryCode | char(2) | Yes | Proposed origin code |
| ProposedUnitDescriptionAr | nvarchar(300) | Yes | Optional Arabic unit/packaging description; paired with ProposedUnitDescriptionEn |
| ProposedUnitDescriptionEn | nvarchar(300) | Yes | Optional English unit/packaging description; paired with ProposedUnitDescriptionAr |
| ProposedAdditionalInfo | nvarchar(max) | Yes | Structured proposal data validated at Central |

**`catalog.ProductRequestDecisions`** — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ProductRequestDecisionId | uniqueidentifier | No | PK; UUID v4 |
| ProductRequestId | uniqueidentifier | No | FK → Central ProductRequests |
| Decision | tinyint | No | Approve=1, Reject=2, ReturnForCorrection=3 |
| Reason | nvarchar(1000) | No | Decision explanation |
| DecidedByUserId | uniqueidentifier | No | Central actor reference |
| DecidedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- ProductRequest header to lines is 1:N; at least one line is required before submission.
- Central decisions are append-only; do not overwrite prior decisions.
- Branch-originated request and Central received copy use the same ProductRequestId and line IDs; no cross-database FK.
- An approved request does not itself create or activate a product. Central creates the actual Product and selects its branch availability after approval.
- Named CHECK `CK_ProductRequests_RequestStatus_Code`: `RequestStatus IN (1,2,3,4,5)` on both Branch-origin and Central-copy tables.
- Named CHECK `CK_ProductRequestDecisions_Decision_Code`: `Decision IN (1,2,3)` on the Central decision table.
- Product requests and decisions are audited.
- Required localized pairs are NOT NULL. Every optional localized pair has a CHECK constraint requiring both columns to be NULL or both to be NOT NULL; whitespace-only validation remains in Domain.
- Column names, lengths and nullability for bilingual fields must match TD-32K identically in Central and Branch projections.

## 4. Pricing and supplier boundaries

- Unit selling price is not stored in `catalog.ProductUnits`. The Pricing module owns `pricing.ProductPrices`, linked to ProductId + ProductUnitId and effective price version.
- Promotion/coupon calculations remain in Pricing & Promotions.
- Supplier-specific purchase prices and supplier item identifiers remain in Procurement. A product may be associated with multiple suppliers.
- Each received batch retains its own actual cost in the Branch inventory batch; the catalogue never stores a weighted-average cost.
- Product changes are published to Branch projections as approved versioned data. A Branch cannot edit the central catalogue.

## 5. Requirement traceability

| Approved requirement/decision | Schema support |
|---|---|
| BRS-PRD-001–007 | Products, categories and ProductBranchAvailability |
| BRS-PRD-008 | ProductRequests, ProductRequestLines and ProductRequestDecisions |
| BRS-PRD-009 | Unique SKU per distinct product/size/type |
| BRS-PRD-010–013 / BAR-01–BAR-03 | ProductBarcodes; multiple optional barcodes and active uniqueness |
| BRS-PRD-014–019 / UNT-01–UNT-03 | ProductUnits and ProductUnitConversions; fractional quantities and up to 3 decimal places |
| BRS-PRD-020–025 | CompositeProductComponents and sale-time component issue snapshots |
| PDI-01–PDI-04 | Product name, image/media, price via Pricing, brand, origin, optional description and product attributes |
| PRD-STATUS-01/02 | ProductStatus; central-only deactivation with historical preservation |
| SUPP-01–SUPP-03 | Supplier/product associations and supplier-specific prices/identifiers in Procurement |

## 6. Technical risks for review

1. Confirm the exact SKU format and whether SKU uniqueness is global; this proposal assumes global uniqueness.
2. Confirm barcode normalization rules for leading zeros, symbologies and check digits; uniqueness is enforced on the canonical stored value.
3. Confirm the supported UnitKind values and how open-pack behavior interacts with package/base unit conversions.
4. Confirm whether one product may have multiple active primary selling units; this proposal assumes exactly one inventory base unit but permits multiple selling units.
5. Confirm the allowed product attribute data types and whether nutritional values need numeric units/precision beyond the generic typed-value model.
6. Confirm product image size/format limits and storage provider separately; no database binary storage is assumed.
7. Confirm the branch request payload retention and whether product requests can contain multiple proposed products in one request; this proposal supports one or more request lines.
8. Confirm the maximum depth/complexity of composite product definitions; cycles are prohibited by this proposal.
9. Confirm whether category changes require an explicit history table beyond the existing audit records.

## 7. Approval boundary and next step

TD-16 specifies Product Catalog only. It does not create database tables or authorize EF Core implementation. Product Catalog has since been reconciled with TD-13/TD-14 and TD-32 physical mappings. The remaining design task is the final package-level Central/Branch schema audit, closure of outstanding evidence gates and explicit owner approval before EF Core or migrations.

**No SQL table, EF Core entity, DDL or migration is created by this document.**


## 8. Owner-approved Product Catalog decision closure — 2026-12-03

The following items from the original technical-risk list are now closed at design level and must not be reopened without a new requirement:

1. **SKU:** globally unique and stable across the chain; reject empty/whitespace-only values, preserve the exact user-entered value without trimming or normalization, and enforce uniqueness using the approved case-insensitive comparison policy.
2. **Barcode:** canonicalization trims surrounding whitespace only and preserves leading zeros; symbology-specific validation and GTIN check-digit validation apply where relevant. Active barcode values are unique across products.
3. **Units:** `UnitKind` is Piece=1, Weight=2, Volume=3, Length=4, Package=5. Every active Product has exactly one inventory base unit and may have multiple sellable units. `IsOpenPackAllowed`, `IsWeightBased` and `QuantityPrecision` (0–3) define supported selling behavior.
4. **Conversions:** conversions are directed `FromProductUnitId` → `ToProductUnitId` pairs with positive `decimal(18,6)` factors and effective periods. The inverse is not assumed or silently generated; overlapping effective periods are rejected transactionally.
5. **Attributes:** typed values are Text, Number, Boolean and Date. Category attributes inherit from ancestors without duplicating definitions; products may use global and applicable category/ancestor definitions. Historical sale values are snapshotted at invoice completion under TD-20.
6. **Composite products:** self-reference and cycles are prohibited; component quantities use the approved three-decimal quantity precision. The schema does not introduce a separate recursive product hierarchy table. A safe maximum composition depth is an implementation guard to be selected and tested, not a new business-policy choice.
7. **Media:** image/file bytes remain in protected Object Storage; SQL stores metadata and references only. Exact size/type/retention limits remain part of the shared security/storage policy.
8. **Product requests:** one request may contain one or more proposed product lines; Central owns the decision and the originating Branch retains its request copy.
9. **Category history:** category/product administrative changes are recorded through the append-only audit model; no separate category-history table is introduced by this decision.

**Remaining evidence gates:** Object Storage file-size/type/security/retention policy; SQL Server execution tests for SKU/barcode/unit/filtered-unique constraints; and Domain/Application cycle-detection plus configured-depth-guard tests for composite products. These are implementation/evidence tasks, not unresolved table-ownership decisions. Nutritional semantics beyond the generic typed attribute model are not introduced as a separate first-release schema.
