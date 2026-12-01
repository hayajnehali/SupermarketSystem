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


## 4. Product catalogue code constraints

Central `catalog.Products.ProductStatus` must have named CHECK `CK_Products_ProductStatus_Code` with `ProductStatus IN (1,2,3)`. Central `catalog.ProductUnits.UnitKind` must have named CHECK `CK_ProductUnits_UnitKind_Code` with `UnitKind IN (1,2,3,4,5)`. The ProductStatus and ProductUnitKind values are explicitly declared in `Central.Domain.ProductCatalog` and must remain numerically aligned with TD-34. The existing `IsWeightBased`/UnitKind semantic rule remains an additional validation; it does not replace the allowlist CHECK.

## 5. Product attribute ValueType code CHECK constraints

The shared persisted `ValueType` catalogue is Text=1, Number=2, Boolean=3, Date=4. Enforce the same allowlist in every database copy that persists these columns:

| Physical field | Required named CHECK | Exact predicate |
|---|---|---|
| `catalog.ProductAttributeDefinitions.ValueType` | `CK_ProductAttributeDefinitions_ValueType_Code` | `ValueType IN (1,2,3,4)` |
| `catalog.ProductAttributes.ValueType` | `CK_ProductAttributes_ValueType_Code` | `ValueType IN (1,2,3,4)` |

The second constraint applies to both Central catalogue authority and Branch read-only catalogue projection. These allowlists are independent of the typed-value-group CHECK: the latter enforces exactly one populated logical value group, while Application validation ensures that the populated group matches the referenced definition's ValueType.
