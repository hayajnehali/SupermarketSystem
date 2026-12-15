# TD-32K — Bilingual Product Catalog Physical Schema

**Version:** 0.2  
**Status:** Owner-approved design direction — merged in PR #72; final cross-schema reconciliation and 226-table field-level review remain pending  
**Date:** 2026-11-28  
**Depends on:** TD-16, TD-26, TD-27, TD-28, TD-32B and the approved `LocalizedString` Value Object in `Supermarket.Domain.Shared`.

## 1. Purpose and authority

This supplement defines the physical representation of Arabic and English catalogue text. It refines the single-language display columns in TD-16 and TD-32B. Where this document specifies paired language columns, it supersedes the corresponding single text column in those documents.

It applies to both:
- Central authoritative catalogue tables in `Supermarket_Central`.
- Read-only catalogue projection tables in every `Supermarket_Branch_{BranchCode}`.

Central remains the only write authority for catalogue master data. Branch receives the same bilingual values through authenticated, versioned Central publications and cannot edit them locally.

This document is a schema design supplement. It does not authorize DDL execution, EF Core implementation, or migrations before the full Central and Branch schema packages are reconciled and approved.

## 2. Bilingual value contract

The Domain Value Object is:

`Supermarket.Domain.Shared.ValueObjects.LocalizedString`

It contains two mandatory strings:
- `Arabic`
- `English`

Rules:
1. Both languages are required together for every required localized field.
2. Neither value may be null, empty, or whitespace-only.
3. Submitted text is preserved exactly. Domain construction must not trim, normalize, change casing, or silently rewrite it.
4. Optional localized fields are either absent in both languages or present and valid in both languages. Half-translations are invalid.
5. Domain does not select the display language. Application/API/UI chooses Arabic or English according to the request/user interface language.
6. Length limits apply independently to each language value and are enforced by the owning Domain type plus the database column length.
7. Equality compares both values using ordinal, case-sensitive comparison.

The Value Object is language-pair specific for this release. A third language requires a separate design decision; it must not be added by silently changing the current two-property contract.

## 3. Central and Branch column mapping

The same column names, SQL types, lengths, nullability and pair constraints must be used in Central and Branch projection databases.

| Table | Replace existing column(s) with | SQL type | Nullability |
|---|---|---|---|
| `catalog.ProductCategories` | `NameAr`, `NameEn` | `nvarchar(150)` each | NOT NULL |
| `catalog.ProductCategories` | `DescriptionAr`, `DescriptionEn` | `nvarchar(500)` each | Both NULL or both NOT NULL |
| `catalog.Brands` | `NameAr`, `NameEn` | `nvarchar(150)` each | NOT NULL |
| `catalog.Brands` | `DescriptionAr`, `DescriptionEn` | `nvarchar(500)` each | Both NULL or both NOT NULL |
| `catalog.Countries` | `NameAr`, `NameEn` | `nvarchar(100)` each | NOT NULL |
| `catalog.Products` | `NameAr`, `NameEn` | `nvarchar(200)` each | NOT NULL |
| `catalog.Products` | `DescriptionAr`, `DescriptionEn` | `nvarchar(2000)` each | Both NULL or both NOT NULL |
| `catalog.ProductUnits` | `UnitNameAr`, `UnitNameEn` | `nvarchar(80)` each | NOT NULL |
| `catalog.ProductAttributeDefinitions` | `NameAr`, `NameEn` | `nvarchar(120)` each | NOT NULL |
| `catalog.ProductAttributeDefinitions` | `DescriptionAr`, `DescriptionEn` | `nvarchar(500)` each | Both NULL or both NOT NULL |
| `catalog.ProductAttributeDefinitions` | `UnitLabelAr`, `UnitLabelEn` | `nvarchar(40)` each | Both NULL or both NOT NULL |
| `catalog.ProductAttributes` | `TextValueAr`, `TextValueEn` | `nvarchar(2000)` each | Both NULL or both NOT NULL; populated as a pair for Text ValueType |
| `catalog.ProductMedia` | `AltTextAr`, `AltTextEn` | `nvarchar(300)` each | Both NULL or both NOT NULL |
| `catalog.ProductRequestLines` | `ProposedNameAr`, `ProposedNameEn` | `nvarchar(200)` each | NOT NULL |
| `catalog.ProductRequestLines` | `ProposedDescriptionAr`, `ProposedDescriptionEn` | `nvarchar(2000)` each | Both NULL or both NOT NULL |
| `catalog.ProductRequestLines` | `ProposedBrandNameAr`, `ProposedBrandNameEn` | `nvarchar(150)` each | Both NULL or both NOT NULL |
| `catalog.ProductRequestLines` | `ProposedUnitDescriptionAr`, `ProposedUnitDescriptionEn` | `nvarchar(300)` each | Both NULL or both NOT NULL |

The old single columns (`Name`, `Description`, `UnitName`, `UnitLabel`, `TextValue`, `AltText`, `ProposedName`, `ProposedDescription`, `ProposedBrandName`, and `ProposedUnitDescription`) are replaced, not retained as duplicate sources of truth.

## 4. Typed product attribute values

`catalog.ProductAttributes` keeps one logical typed value per definition. Stable `ValueType` codes are shared by `catalog.ProductAttributeDefinitions`, `catalog.ProductAttributes` and POS invoice attribute snapshots: `1 = Text`, `2 = Number`, `3 = Boolean`, and `4 = Date`. These values are persisted contract codes and must never be silently reassigned.

- Text: `TextValueAr` and `TextValueEn` are both populated.
- Number: `NumberValue` is populated; numeric value remains language-neutral `decimal(18,6)`.
- Boolean: `BooleanValue` is populated; it remains language-neutral `bit`.
- Date: `DateValue` is populated; it remains language-neutral `date`.

The other value groups must be null. The CHECK constraint must treat the two text columns as one logical Text value, not as two independent populated values. Conceptually:

```sql
CHECK (
    (TextValueAr IS NOT NULL AND TextValueEn IS NOT NULL
        AND NumberValue IS NULL AND BooleanValue IS NULL AND DateValue IS NULL)
 OR (TextValueAr IS NULL AND TextValueEn IS NULL
        AND NumberValue IS NOT NULL AND BooleanValue IS NULL AND DateValue IS NULL)
 OR (TextValueAr IS NULL AND TextValueEn IS NULL
        AND NumberValue IS NULL AND BooleanValue IS NOT NULL AND DateValue IS NULL)
 OR (TextValueAr IS NULL AND TextValueEn IS NULL
        AND NumberValue IS NULL AND BooleanValue IS NULL AND DateValue IS NOT NULL)
)
```

The database CHECK enforces one populated logical value group. The Application layer additionally validates that the populated group matches the referenced definition's `ValueType`; a SQL CHECK cannot inspect the other row's definition. The existing uniqueness rule on `(ProductId, ProductAttributeDefinitionId)` remains.

Text attributes are bilingual because these are catalogue attributes that may be displayed to staff or customers. Number, Boolean and Date are stored once and formatted by the Presentation layer. `UnitLabelAr`/`UnitLabelEn` are optional descriptive labels only; they do not perform unit conversion.

## 5. Product request payloads

Branch-originated product proposals use the same bilingual contract for proposed names and descriptions. The Central review copy preserves the exact submitted Arabic and English values and the original request/line GUIDs.

`ProposedAdditionalInfo` remains structured proposal data, not a free-form replacement for the typed fields above. Its versioned contract must define bilingual properties explicitly for any additional user-facing text. It must not contain executable content or become an unvalidated second product schema.

Internal workflow notes such as `RequestReason` and decision `Reason` remain operational notes and are not forced into `LocalizedString` unless a later requirement makes them customer-facing.

## 6. EF Core mapping contract

- Map each `LocalizedString` as an owned value object in the owner's table; do not create translation tables.
- Use explicit column names from Section 3. Do not rely on EF Core naming conventions for language columns.
- Required localized navigations are configured as required; optional localized navigations are configured as optional and must materialize as null only when both mapped columns are null.
- Preserve the Value Object's public constructor binding to `Arabic` and `English`; test EF materialization explicitly. Do not add a public parameterless constructor solely for EF without a demonstrated need.
- Configure each property's max length independently to match the owning field.
- Configure optional pairs so one-null/one-non-null states cannot be written by the Domain/Application path; add pair CHECK constraints in SQL for defense in depth.
- Do not add EF Core references to Domain or Domain.Shared. Mapping belongs in Central.Infrastructure and Branch.Infrastructure independently.

## 7. Synchronization and projection contract

- Central publications carry both language values for every localized field; no translation lookup is required at Branch.
- Publication schema version changes when the bilingual payload contract changes.
- Branch validates required language pairs and the publication schema version before applying a package.
- The catalogue projection is applied atomically according to the existing TD-05 publication rules. An incomplete package must not be marked as the applied version.
- Central and Branch use identical source column names, lengths and nullability for corresponding catalogue projection rows.
- Product, category, brand, country, unit, attribute definition/value, media metadata and availability projections preserve both language values.
- Branch APIs expose no create/update/delete use cases for centrally owned catalogue rows.

## 8. Constraints, indexes and validation

- Existing PKs, FKs, unique indexes, filtered indexes, rowversion columns, status constraints and delete behavior remain unchanged unless explicitly revised above.
- Add pair CHECK constraints for each optional localized pair: both columns are NULL or both are NOT NULL. Deterministic names and exact predicates for every optional localized pair are declared in TD-32B §16; the `ProductAttributes` bilingual text pair is enforced by `CK_ProductAttributes_ValueGroup_ExactlyOne` (§4 above) rather than by a separate pair CHECK.
- Required localized pairs are NOT NULL at the database level.
- Domain validation rejects whitespace-only values. Database pair checks are defense in depth and do not replace Domain validation.
- No index is added to localized description or text columns by default. Search indexing is a separate query/performance decision.
- Preserve existing SKU, CategoryCode, BrandCode, CountryCode and UnitCode comparison/casing policies; bilingual support does not alter identifiers.
- The Branch-local read-only `catalog.ProductUnits` projection must expose a unique alternate key on `(ProductId, ProductUnitId)` in addition to its `ProductUnitId` primary key. This permits `sales.SalesInvoiceLines` to enforce a composite FK that proves the selected selling unit belongs to the selected product; it does not change catalogue ownership or permit Branch edits.

## 9. Tests by lifecycle gate

1. Domain tests prove both languages are mandatory, whitespace-only values fail, submitted text is preserved, and equality compares both languages.
2. **Phase 9 only — after Central/Branch schema approval and EF Core mapping authorization:** EF Core tests materialize required and optional `LocalizedString` values from SQL Server. This is not a Phase 7 approval prerequisite.
3. SQL Server tests reject half-populated optional pairs.
4. SQL Server tests accept a valid bilingual Text attribute pair and reject missing/half-populated text pairs.
5. SQL Server tests accept each non-text typed value with both text columns null.
6. Application tests reject a typed value group that does not match the definition's ValueType.
7. Central publication tests prove both languages are included in the versioned payload.
8. Branch projection tests prove both languages are applied atomically and cannot be locally edited.
9. Product request tests prove Arabic/English proposal values and stable IDs survive Branch-to-Central synchronization unchanged.
10. Brand and ProductAttributeDefinition optional description pairs reject half-populated states in SQL Server and accept both-null/both-valid states.

**Phase 7 boundary:** Before schema approval, use Domain tests and direct SQL Server contract tests for the bilingual column and CHECK shape. Do not create EF Core mappings or run EF materialization tests before the Phase 9 gate; doing so would violate ROADMAP-TO-API.

## 10. Approval and migration boundary

This supplement records the approved bilingual design direction and is intended to be reviewed together with TD-16, TD-32B, TD-32 and TD-05. It does not authorize a migration by itself.

No Central or Branch migration may be generated until:
- The complete Central and Branch physical schema packages are reconciled.
- The bilingual column mapping is included in both databases.
- The publication DTO/schema version is reviewed.
- SQL Server integration tests demonstrate the constraints and atomic projection behavior.
- The owner approves the complete physical schema baseline for implementation.
