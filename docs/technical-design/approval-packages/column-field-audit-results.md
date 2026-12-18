# Phase 7 Field Audit — Results

**Scope:** TD-13 226 active physical tables, split into Central and Branch packages. Excluded: `operations.PayrollTrackingRecords` (deferred nonphysical placeholder) and `payments.RefundAttempts` (first-release exclusion).

## Column audit

- Sources scanned: TD-12, TD-15–TD-23 and TD-32A–TD-32M.
- Field definition records extracted: **2,806 unique source rows** across **226/226 tables**. Central/Branch CSVs duplicate shared database placements by design.
- Every field row has a name, SQL type, nullability, non-empty contract, source document and line number.
- Every table has a declared primary-key field: **226/226**; all are `uniqueidentifier NOT NULL`.
- Invalid/missing nullability: **0**; missing SQL type: **0**; missing field contract: **0**; duplicate field within one source matrix: **0**; invalid rowversion nullability: **0**.
- Cross-source SQL type/nullability comparison: **0 unresolved mismatches**. One documented physical refinement remains: `procurement.Suppliers.SupplierCode` is `nvarchar(40)` in TD-17 and `nvarchar(40) COLLATE Latin1_General_100_BIN2` in TD-32C §17.1. The physical collation specifies exact case-sensitive uniqueness and is consistent with TD-32C §2; it does not change the type, length or nullability.

## Relationships, keys, indexes and CHECKs

- Central/Branch placement is reconciled for all 226 rows, including 11 child rows whose placement now explicitly inherits the approved parent placement.
- TD-32I–TD-32M authority/projection/relationship reconciliation is complete in TD-52 §17. TD-14 relationship crosswalk covers all inventory names.
- All 49 non-guardrail design findings have recorded dispositions in TD-52 §2–§5. Four findings (F-46-04, F-47-04, F-48-03, F-51-04) are owner-classified Application/Worker/operations runtime gates, not missing physical schema definitions. F-50-05 is the release exclusion for the deferred payroll placeholder.
- The TD-36 source index (263 references) and TD-37 manifest (462 rows) were validated against their source constraints, including numeric allowlist parity; no name or source-line mismatches remain.
- SQL Server 2025 contract test evidence is limited to the executed isolated contracts recorded in TD-41–TD-52; it is not claimed as deployed-catalog evidence or as a runtime test for the four separate implementation gates.

## Gate disposition

**Central/Branch schema audit:** complete at approved-definition/source level, with the SupplierCode collation refinement documented above and runtime evidence gates kept separate. **No unapproved schema shape or business rule was added.**

**Owner decision:** The owner directed approval and transition to Phase 9 on 2026-12-18. Central and Branch physical schema packages are approved for local EF Core configuration work. The separate production-security gate remains open.

**Phase 9 boundary:** CentralDbContext, BranchDbContext and entity configurations only. No migrations, production DDL, Offline verifier enablement or production deployment.
