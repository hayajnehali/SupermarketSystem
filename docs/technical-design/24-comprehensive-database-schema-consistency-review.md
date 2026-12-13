# TD-24 — Comprehensive Database Schema Consistency Review and ERD Baseline

**Version:** 0.2  
**Status:** Approved by owner (2026-11-28) — logical baseline; physical schemas remain pending  
**Date:** 2026-11-07  
**Scope:** Cross-document verification of TD-13 through TD-23 against TD-12 and the approved BRS/decision baseline.  
**Purpose:** Confirm table inventory coverage, primary-key convention, ownership, relationships and implementation boundaries before producing the final module ERDs and physical schema package.

## 1. Review result

The logical database design is now organized into a complete inventory, a relationship catalogue and detailed module schemas. This review checks that these documents agree with each other; it does not create or modify business policy.

| Review item | Result |
|---|---|
| TD-13 inventory rows | 227 unique table entries |
| Synchronization infrastructure tables | 5, specified physically in TD-12 |
| Domain table candidates (including the PayrollTrackingRecords placeholder) | 222 |
| Domain tables with detailed schema in TD-15–TD-23 | 206 |
| Payroll tracking | 1 Central placeholder; intentionally not column-designed until the approved FIN-03 scope is mapped |
| Relationship references in TD-14 | All referenced domain tables exist in TD-13 |
| Primary-key declarations in TD-15–TD-23 | 206 checked; all `uniqueidentifier` |
| Synchronization PK declarations in TD-12 | 5 checked; all `uniqueidentifier` |
| Malformed Markdown table rows in reviewed schemas | None found in this review |
| Cross-database SQL foreign keys | Prohibited; cross-site references are GUID correlations/contracts |

**Conclusion:** The current TD-13 inventory contains 227 unique entries: 221 fully specified domain tables, five synchronization tables and one PayrollTrackingRecords placeholder. The 206 PK declarations audited directly in TD-15–TD-23 use `uniqueidentifier`; the additional physical-supplement tables are separately specified in TD-32 and remain subject to the final cross-document audit. The payroll row remains a named placeholder, not an approved detailed payroll schema.

## 2. Documents covered

| Document | Purpose | Review result |
|---|---|---|
| TD-12 | Physical SQL Server schema for durable synchronization | Five infrastructure tables; Guid PK convention |
| TD-13 | Complete candidate table inventory | 227 unique entries; includes the five approved addendum tables, three TD-32M inventory additions, SalesInvoiceLineAttributeSnapshots and SalesInvoiceDiscountLineAllocations; no generic reporting-read-model pseudo-table |
| TD-14 | Logical relationships/cardinalities and local FK boundaries | All referenced domain tables resolve to TD-13 |
| TD-15 | Organization, employee, identity integration and access snapshots | Detailed |
| TD-16 | Product catalog | Detailed |
| TD-17 | Suppliers and procurement | Detailed |
| TD-18 | Inventory and stock | Detailed, including stock-increase requests and stocktake session events |
| TD-19 | Pricing, promotions and coupons | Detailed |
| TD-20 | POS, sales, invoices, returns and exchanges | Detailed |
| TD-21 | Payments, refunds and reconciliation | Detailed |
| TD-22 | Online orders, customer, loyalty and fulfillment | Detailed |
| TD-23 | Expenses, payroll boundary, cash deposits, maintenance, alerts, audit and reporting | Detailed except payroll placeholder |

The old `reporting.*ReadModels` inventory row was removed because it described a family of derived query projections, not one concrete relational table. Read models remain part of the reporting design but are not counted as physical business tables.

## 3. Primary-key and foreign-key audit

### 3.1 Primary keys

- All detailed domain tables use `Guid` in C# and `uniqueidentifier` in SQL Server.
- The five TD-12 synchronization tables also use `Guid` / `uniqueidentifier`.
- Integer identity primary keys are not permitted.
- Integer/`bigint` columns remain valid for counters, version numbers, sequence values, attempt numbers and ordering; they are not primary keys.
- All FKs use the same Guid type as the referenced PK.
- UUID v4 (`Guid.NewGuid()`) is the approved identity generation convention. Domain entities generate IDs in `EntityBase`; non-domain persistence records generate IDs at their owning Application boundary. Sequential GUID generation is not used.

### 3.2 Foreign-key boundaries

- SQL FKs are allowed only within the same physical database.
- Central-to-Branch and Branch-to-Central relationships use stable GUID references, approved API contracts and synchronization messages.
- No Central database query or FK may reach into a Branch database.
- A Branch may hold local read-only projections of centrally owned master data; those projections do not become independent authorities.
- Historical transactions retain GUID references and immutable snapshots even when a master record is deactivated or changed.

## 4. Ownership consistency

| Data domain | Authoritative owner | Branch behavior |
|---|---|---|
| Branches, employees, roles, permissions, device registration | Central | Local access/device/policy snapshots only |
| Product catalog, product availability, supplier master | Central | Read-only approved projections |
| Purchase requests/approvals/orders | Central | Branch request origin and physical receiving facts |
| Physical stock, batches, movements, reservations | Each Branch | Branch owns only its own physical stock |
| Prices, promotions, coupons | Central | Approved versioned local snapshots; no local edits |
| POS invoices, shifts, cash drawer | Each Branch | Central immutable synchronized history |
| Online orders and checkout reservations | Central | Assigned-order projection and local stock reservation acceptance |
| Payment provider config/events and online payment | Central | POS transaction origin remains Branch-correlated |
| Customer profile, OTP, loyalty authority and complaints | Central | Minimum assigned customer/loyalty projection only |
| Picking, delivery attempt, pickup and physical return-to-branch facts | Branch execution | Central assignment, policy, dispute and review authority |
| Expenses | Central approval/review | Branch request/execution origin |
| Payroll tracking | Central | No Branch copy |
| Cash deposits | Central | Branch shift/reconciliation facts are referenced |
| Maintenance | Central workflow/assignment/closure | Branch request and operational confirmation |
| Alerts, audit, security review and management reports | Central authority; Branch local event origin where applicable | Local audit/security events synchronize to Central |

## 5. Logical ERD — module and database boundaries

This is the module-level ERD baseline. TD-14 contains the detailed table-level parent/child cardinalities. Arrows below mean controlled data publication, API/command or event synchronization; they do not represent cross-database SQL FKs.

```mermaid
flowchart LR
  subgraph C["Central Database"]
    ORG["Organization and Access"]
    CAT["Product Catalog"]
    PUR["Suppliers and Procurement"]
    PRICE["Pricing and Promotions"]
    CRM["Customers and Loyalty"]
    WEB["Online Orders and Reservations"]
    PAY["Payments and Refunds"]
    FC["Fulfillment Control"]
    OPS["Expenses and Maintenance"]
    CTRL["Alerts, Audit, Security and Reports"]
    CSYNC["Central APIs and Workers"]
  end

  subgraph B["Each Branch Database"]
    ACCESS["Access and Policy Snapshots"]
    MASTER["Catalog and Price Projections"]
    POS["POS, Sales, Invoices and Returns"]
    STOCK["Inventory, Batches and Reservations"]
    EXEC["Picking, Delivery and Pickup Execution"]
    LOCAL["Branch Request and Execution Evidence"]
    SYNC["Outbox, Inbox, Commands and Checkpoints"]
  end

  ORG --> ACCESS
  CAT --> MASTER
  PRICE --> MASTER
  WEB --> STOCK
  WEB --> EXEC
  PUR --> STOCK
  POS --> STOCK
  STOCK --> PUR
  POS --> PAY
  PAY --> WEB
  FC --> EXEC
  EXEC --> FC
  LOCAL --> OPS
  STOCK --> CTRL
  POS --> CTRL
  SYNC <--> C
```

### 5.1 Transaction ownership

- POS sale completion is atomic within the Branch database for invoice, stock issue, payment allocation and Outbox record. Online provider payments are verified centrally; an independent POS bank-terminal result is recorded by the cashier and is not represented as automated provider verification.
- Online order confirmation is Central-owned; Branch stock reservation is a separate local atomic operation and must be acknowledged before the order proceeds.
- Stocktake freeze/adjustment, transfer, excess receiving, disposal, cancellation and refund-method exception use Central decisions followed by authenticated Branch commands where physical Branch state must change.
- No distributed SQL transaction is assumed. Outbox/Inbox, OperationId idempotency and durable acknowledgements provide cross-site recovery.

## 6. Cross-document corrections completed during consistency review

The following mismatches were corrected in the documentation branch for this review:

1. Added the Central `org.RuntimePolicies` source table to match the Branch `org.BranchRuntimePolicies` projection.
2. Added `catalog.ProductBranchAvailability` and explicit relationships to Central Branch/Product masters.
3. Added `procurement.SupplierReturnTerms`, per-line purchase/receipt decision tables, supplier invoice lines, supplier return events and settlements.
4. Added `inventory.ExpiryAlertPolicies`, disposal decision lines and full table-level specifications for stock-increase requests/decisions and stocktake session events.
5. Added `pricing.PromotionVersions` so Branch promotion snapshot versions have an explicit Central publication source.
6. Added POS suspended carts, drawer reconciliation, invoice discount/cancellation records, original-batch return allocations and no-invoice return exception decisions.
7. Added payment provider configuration, refund-method exception decisions and transaction-level reconciliation lines.
8. Added customer duplicate resolution, loyalty point lots/allocations, complaint assignments, order cancellation line decisions, fulfillment exception line decisions, picking scans, failed-delivery return inspections and pickup non-collection decisions.
9. Added maintenance request events, alert actions and Central security-event reviews.
10. Removed the generic reporting read-model family from the physical table inventory and documented it as derived projections.
11. Made the one-reservation-per-order relationship explicit and clarified that accepted Branch reservations are not released by a Branch-local timer; Central sends the release command.
12. Corrected the explicit fulfillment decision-line heading and confirmed the stocktake event table has its own Guid PK.

## 7. Consolidated implementation-impacting decisions

This is the current consolidated list of unresolved technical decisions after applying owner-approved business decisions and design decisions through TD-32L (2026-11-29). Resolved items are carried forward as constraints and must not be reopened as business-policy questions. The remaining open items below are implementation/schema gates, not a request to revisit already approved business rules.

### 7.1 Resolved decisions — carry forward as constraints

1. **Unified Identity:** One Central `auth.Users` ASP.NET Core Identity store with Guid keys and required `AccountType` (Employee or Customer); separate one-to-one `org.Employees` / `crm.Customers` profiles; one account cannot own both profiles. Employee roles map to `org.Roles`. Application Layer validation and transactional profile creation enforce this separation; no database-level cross-table XOR constraint is required. Ordinary per-table PK/FK/unique constraints remain applicable.
2. **Independent POS bank terminal:** The bank terminal is operated independently outside the application. Cashier records the observed successful result and optional receipt/reference. No terminal API, SDK, network integration, provider event or automated bank verification.
3. **Customer refunds:** All customer refunds are paid in cash from the responsible Branch cash drawer, regardless of original tender. If the original payment included electronic tender, prior Central approval and a recorded reason are mandatory. Refunds remain linked to original successful payment transaction(s); cumulative successful refunds cannot exceed the paid amount. No provider-based customer refund execution.
4. **OTP policy:** Expiry, maximum verification attempts, resend cooldown and resend limits are fixed application-code constants, not centrally configurable. Exact numeric values and provider/security implementation details remain a security implementation specification, not a schema setting.
5. **Payroll boundary:** Central payroll tracking only; no payroll engine, attendance, leave or salary-calculation system is in scope. Detailed tracking fields remain intentionally deferred.
6. **Branch order/customer access:** Branch receives only assigned orders and the minimum approved customer/order fields needed to fulfill them; no customer-profile search/browse and no access to unassigned orders.
7. **Expense workflow:** Central approval is required before a Branch expense is executed; Branch records actual amount and supporting evidence afterward.
8. **Central cash deposits:** One Central deposit may cover multiple Branch shifts, with separately traceable shift details and duplicate prevention. Only an authorized Central employee confirms receipt and closes the deposit.
9. **Maintenance requests:** A request may be created for an unregistered device; device description and location are required.
10. **Alerts and audit:** Immediate event alerts and scheduled threshold/periodic alerts are supported; retry/failure history is retained without changing the source event. Ordinary users cannot edit/delete audit records; Central controls protected archival.
11. **Reporting:** Central relational read models are the initial reporting approach; no Data Warehouse is introduced in this scope.
12. **Stocktake variance batch posting:** TD-32M defines exact batch/location allocations, explicit cost basis, atomic Branch posting and partial-approval remainder handling. No FIFO/FEFO assumption is introduced.
13. **Partial transfer receipt lifecycle:** TD-32M defines one immutable receipt fact and one destination batch per accepted installment; original batch quantity remains immutable.
14. **Branch Domain enum mappings:** Stable byte values from the merged Domain enums are mirrored in TD-18/TD-20/TD-21, including inventory location/batch/movement/reservation types, cashier shifts/drawer transactions, invoice/payment statuses, suspended sales and sales returns; matching SQL CHECK constraints are recorded.

Additional owner-approved technical decisions from TD-30/TD-31 and physical clarifications TD-32A–TD-32M are consolidated in §11.1. Those resolved contracts supersede the earlier open-question wording and must not be reopened.

### 7.2 Remaining open technical and implementation gates

1. **Offline employee credential verifier (High):** Complete the threat model, cryptographic construction, key custody/rotation, revocation and lifecycle for Branch-local employee Offline authentication. Branch DB must not copy Central password hashes, security stamps or reusable Central tokens.
2. **Customer token transport/lifetime (High):** Finalize access/refresh token transport, lifetimes and revocation behavior beyond the approved `auth.CustomerSessions` persistence/hash/rotation boundary.
3. **Online-order refund handover evidence (High):** Customer verification is already defined as `ManualDocumentOrIdentityCheck`; no OTP or e-signature is introduced. Finalize receipt/evidence capture, handover audit fields and retention before implementing the affected fulfillment experience. Refund authority, durable command, same RefundId/OperationId and Branch cash execution are approved.
4. **Supplier payment references (Medium):** Define the numeric `SupplierPaymentMethod` code list and exact SQL collation/comparison policy for `PaymentReference` before DDL. `SupplierCode` global uniqueness is resolved by TD-32C: centrally assigned, globally unique and immutable.
5. **Base quantity precision — RESOLVED:** `BaseUnitConversionFactorSnapshot` uses canonical `decimal(18,6)` across Central and Branch under TD-26, TD-32L §14 and TD-32M §2.1. Earlier `decimal(18,9)` wording is superseded. Quantity remains `decimal(18,3)`; do not reuse monetary rounding rules. SQL mapping and conversion integration tests remain implementation evidence.
6. **Retention/privacy (High):** Approve legally validated retention periods, archival schedule, redaction and access controls for personal, financial, audit, security and attachment data.
7. **Provider adapter implementation (Medium):** Validate provider-specific signatures, callback payloads, API versions and timeout/reconciliation behavior against official provider contracts; account-scoped idempotency is already specified.
8. **POS edge-case acceptance (Medium):** The POS design contracts are reconciled in TD-20/TD-32G, including atomic sale/Outbox, invoice-gap behavior, per-quantity inspection/disposition, one active shift per cashier per Branch, paid-cancellation compensation/recovery, new-batch restoration for sellable returns, and versioned SHA-256 print artifacts. These design questions are closed; SQL Server concurrency, idempotency, batch-lineage and artifact-integrity tests remain implementation evidence gates. Print retention duration remains governed by the legally validated retention matrix.
9. **Reporting calculations (Medium):** Define exact report formulas, filters, rounding examples and reconciliation acceptance criteria using actual batch-cost lineage before each report is implemented.
10. **SQL Server integration proof (High):** Run and pass SQL Server 2025 tests for constraints, filtered indexes, rowversion, idempotency, projection ordering, stock/refund/payment concurrency and durable recovery.
11. **Branch physical schema completion (High):** Complete the Branch physical package and reconcile TD-32D/E/G/M and all Branch projections against the Central physical mappings before freezing either schema package.
12. **Refund-method exception decision cardinality — resolved:** TD-21 and TD-14 already require exactly one final Central decision per request and a UNIQUE request FK. TD-32H now explicitly carries that physical unique constraint; implementation and SQL Server verification remain evidence gates.
13. **Stable tinyint code registry (High):** TD-26 requires stable numeric values and SQL CHECK constraints for small status/type codes. Many TD-15–TD-23 status/type/reason fields still list symbolic labels without numeric assignments. Produce one deduplicated registry, distinguish enums from counters/precision/snapshots, and align the approved values with Domain enums before schema freeze.

### 7.3 Deliberately deferred — not a blocker for the first schema slice

- **Payroll detailed fields/tables:** remain undefined until a separate approved tracking scope exists.
- **Tax/e-invoicing engine:** placeholders only; no tax engine or provider integration.

## 8. Readiness gate

| Gate | State |
|---|---|
| Candidate table inventory and table count | 226 inventory entries: 220 fully specified domain tables + five synchronization tables + one PayrollTrackingRecords placeholder |
| Central/Branch ownership map | Owner-approved logical baseline; physical projection ownership refined in TD-32A–TD-32M |
| Logical relationships/cardinalities | Owner-approved logical baseline; updated for physical additions and Central/Branch correlation boundaries |
| Guid PK and local FK convention | Verified in design documents |
| Module-level ERD baseline | Owner-approved logical baseline; reconcile TD-32A–TD-32M additions and Central/Branch projections before schema freeze |
| Detailed domain schemas TD-15–TD-23 | Owner-approved logical baseline; cross-reconcile later physical amendments |
| Cross-document POS refund policy (TD-20/TD-21) | Reconciled in this revision |
| Approved business and technical decisions through TD-32M (2026-11-29) | Carried into this consolidated list |
| Remaining implementation-impacting decisions | Listed in §7.2; require staged review |
| Stable tinyint code registry | Partially aligned for implemented Branch enums; remaining module status/type/reason values and CHECK constraints require a complete deduplicated registry |
| SQL physical schema, indexes and concurrency proof | Central/Branch draft supplements TD-32A–TD-32M prepared; SQL Server integration proof not started |
| EF Core entities/configurations | Not started |
| SQL migrations and integration tests | Not started |

**Implementation remains blocked.** Do not generate EF Core entities, DDL or migrations until the logical schema and the implementation-impacting decisions required for the relevant module are approved, TD-26 physical standards are approved, and final module ERDs are reconciled.

## 9. Approval boundary

TD-24 is a consistency review, not owner approval of TD-13–TD-23. It confirms document alignment and records remaining technical decisions. No business rule is changed, and no SQL table, EF Core entity, DDL or migration is created by this document.


## 10. Owner approval and implementation decision closure — 2026-11-28

The owner approved the logical database design package TD-13 through TD-25 as the baseline for the next physical-design stage, together with the SQL/EF Core standards in TD-26 and architecture/project blueprints in TD-27 and TD-28.

The following implementation contracts are now recorded in TD-31 and supersede the corresponding open-choice questions in §7.2:
- Provider callback idempotency, duplicate/out-of-order handling and ambiguous-timeout reconciliation.
- Proportional split-tender refund allocation, preserving cash-only payout.
- Central-approved online refund with Branch cash handover and durable acknowledgement.
- Offline limited promotion/coupon redemption only with a centrally issued Branch quota; otherwise reject while Offline.
- Offline loyalty earning may be pending; redemption is Online-only.
- One Central supplier payment may allocate across multiple supplier invoices; TD-17 is amended accordingly.
- JOD midpoint rounding uses AwayFromZero at the final invoice boundary.
- Promotion stacking is opt-in, with deterministic precedence and versioned allowlisted rules.
- Durable receiving/stocktake command recovery and idempotent acknowledgement.
- Atomic stock/refund/invoice-sequence/drawer/Outbox concurrency contracts.
- POS return lineage, per-quantity inspection, compensating paid cancellation, retained reprint snapshot and one active cashier shift per Branch.
- Reporting profit uses actual historical batch cost and identifies synchronization freshness.

TD-30 remains authoritative for the eight decisions it records. TD-31 adds the accepted implementation contracts. The exact Offline credential-verifier cryptographic construction, provider-specific adapter details, legally validated retention schedule, and detailed promotion catalogue remain implementation specifications to complete before their affected features are built.

### 10.1 Updated readiness gate

| Gate | State |
|---|---|
| TD-13–TD-25 logical inventory, ownership, relationships, detailed module schemas and ERDs | Owner-approved baseline; physical reconciliation still required |
| Guid PK and local-FK convention | Verified and approved |
| TD-26 SQL Server / EF Core standards | Owner-approved |
| TD-27 Clean Architecture / Pragmatic DDD | Owner-approved |
| TD-28 solution/project structure | Owner-approved |
| TD-29 unified Identity model | Owner-approved |
| TD-30 final technical decisions | Owner-approved |
| TD-31 implementation contracts | Owner-approved |
| Central physical schema | Draft TD-32A–TD-32L produced; final cross-document review and frozen-baseline approval pending |
| Branch physical schema | Physical supplements exist (TD-32D/E/G/M and shared projection mappings); complete Branch package and Central/Branch reconciliation pending |
| EF Core entities/configurations and migrations | Not started; remain blocked pending final Central and Branch physical schema approval |
| Offline credential cryptographic implementation | Security specification and testing required before Offline login feature |
| Retention schedule/legal validation | Required before production rollout |

**Implementation boundary:** Logical design and architecture approval do not authorize immediate DDL, EF Core entities or migrations. The next design deliverable is the complete Central and Branch physical schema package, reviewed independently and then cross-checked for synchronization boundaries. No production database code is created by this approval record.


## 11. Central physical-schema reconciliation status — 2026-11-29

The owner-approved recommendations from the Central Database review are recorded in the current TD-32 physical supplements and cross-reconciled with TD-13, TD-14, TD-17, TD-21 and TD-23. This is a design reconciliation update; it does not change the approved logical business baseline or authorize migrations.

### 11.1 Resolved or physically specified items from §7.2

| Earlier item | Current status | Authoritative records |
|---|---|---|
| Identity/session persistence | Partially resolved: unified Identity mapping, LoginAttempts and separate CustomerSessions are specified. Employee Offline verifier cryptography, exact token format/lifetimes and remaining security lifecycle still require security review. | TD-29, TD-32A, TD-06 |
| Payment-provider idempotency | Provider-account identity, account-scoped event uniqueness/idempotency and durable callback handling are specified. Provider-specific adapter signature/API details remain implementation gates. | TD-31, TD-32H |
| Split-tender refund allocation | Resolved: proportional allocation and deterministic rounding remainder are specified. | TD-31, TD-32H |
| Online-order cash refund handover | Approval authority, durable command, same RefundId/OperationId, Branch cash execution and acknowledgement are specified. Customer verification and receipt/evidence UX must be finalized in the fulfillment/API implementation contract before coding. | TD-31, TD-21, TD-32G, TD-32H |
| Offline promotion/coupon limits | Resolved: finite Central-issued Branch quota is required for capped Offline redemption; otherwise reject. Physical quota columns/indexes are specified. | TD-31, TD-32F |
| Offline loyalty redemption | Resolved: Offline earning may be pending; redemption is Online-only. | TD-31 |
| Supplier payment allocation | Resolved: one Central payment header may allocate to multiple invoices of the same supplier; same-supplier composite keys and outstanding caps are specified. | TD-31, TD-32C, TD-17 |
| JOD rounding | Resolved: AwayFromZero at the final two-decimal invoice boundary; no intermediate monetary rounding. | TD-30, TD-31 |
| Promotion rule catalogue | Resolved for first release: allowlisted conditions/operators/rewards and deterministic stacking/precedence are specified. | TD-31, TD-32F |
| Receiving/stocktake recovery | Durable commands, acknowledgements, restart recovery and stocktake lock lifecycle are specified. | TD-31, TD-32L |
| Online order reservation to Branch line reservations | Central keeps one OrderReservation per order; Branch creates one StockReservation per order line under that reservation, with idempotency scoped by order line. | TD-18, TD-22, TD-32L |
| Concurrency contracts | Application/SQL algorithms are specified for stock, refunds, supplier allocations, idempotency and governance; SQL Server integration proof remains required. | TD-30, TD-31, TD-32C, TD-32F, TD-32G, TD-32L |
| POS operational details | Invoice gaps, shift uniqueness, cancellation compensation, reprint source and offline Central cancellation/exception recovery are specified. TD-32G maps per-quantity inspection and ties each disposition to its inspected quantity. Original-batch restoration for returned stock and print-artifact retention period remain open. | TD-31, TD-32G |
| Reporting calculations | Source lineage and batch-cost basis are defined; exact formula examples and report-by-report acceptance tests remain before each report implementation. | TD-23, TD-31, TD-32J |
| Supplier identifiers and payment reference | SupplierCode is centrally assigned, globally unique and immutable. SupplierPaymentMethod numeric codes and PaymentReference comparison collation remain unresolved before DDL. | TD-32C | 
| Stocktake variance batch posting | Resolved: each approved variance is allocated to exact batch/location targets with explicit cost basis; posting is atomic, and partial approvals leave the remainder open. | TD-32M |
| Partial transfer receipt lifecycle | Resolved: each accepted installment is a separate receipt line and destination batch; original batch quantity remains immutable. | TD-32M |

### 11.2 Still open and intentionally gated

1. Offline employee credential-verifier cryptographic construction, key custody/rotation, revocation and threat-model validation.
2. Customer authentication token transport, access/refresh lifetime and revocation details beyond the approved CustomerSessions persistence boundary.
3. Receipt/evidence capture, handover audit fields and retention for online-order cash handover; the approved verification method is ManualDocumentOrIdentityCheck, with no OTP/e-signature.
4. SupplierPaymentMethod numeric code list and PaymentReference SQL collation/comparison policy before DDL. SupplierCode global uniqueness is resolved by TD-32C: centrally assigned, globally unique and immutable.
5. Unit-conversion precision — RESOLVED: `decimal(18,6)` is canonical for all conversion factors and immutable snapshots under TD-26, TD-32L §14 and TD-32M §2.1; quantity remains `decimal(18,3)`. Only mapping and SQL Server test evidence remains.
6. Legally validated retention periods, archival schedule and privacy/redaction controls for personal, financial, audit, security and attachment data.
7. Provider-specific adapter contracts and official-provider signature/event/API compatibility tests.
8. POS design questions are closed by TD-20/TD-32G: per-quantity inspection and disposition linkage; original-batch restoration through a new Branch batch with historical cost and provenance; offline Central cancellation recovery; and versioned rendered print artifacts with SHA-256 metadata. Remaining work is implementation evidence (SQL concurrency, idempotency, batch lineage and artifact integrity). Artifact retention duration follows the legally validated retention matrix.
9. Exact report formulas, filters, rounding examples and reconciliation acceptance criteria for each report.
10. SQL Server 2025 integration tests for constraints, filtered indexes, rowversion, idempotency, projection ordering, stock/refund/payment concurrency and durable recovery.
11. Completion of the Branch physical schema package and full Central/Branch projection reconciliation.
12. RefundMethodExceptionDecision cardinality: TD-21 defines a Central decision FK to the request but no unique constraint on RefundMethodExceptionRequestId. Confirm whether the model permits multiple decision rows or requires exactly one final decision before freezing the relationship/index.
13. `online.StorePolicies.ApprovedByUserId` actor reference: TD-22 identifies a Central actor but does not specify whether this is a local FK to `auth.Users` or a non-FK actor correlation. Confirm the intended constraint before freezing the policy schema.

**Closed by approved TD-32M (2026-11-29):** Stocktake variance posting is allocated explicitly to batch/location targets with an approved cost basis; FIFO/FEFO is not inferred. Partial approvals retain an unresolved remainder, and new adjustment batches require an explicit approved cost basis.

### 11.3 Physical-schema readiness gate

- The physical schema package is documented across TD-32A–TD-32M, including the 2026-11-29 reconciliation amendments. It is not yet a final owner-approved frozen physical baseline; cross-document review and the PR review/merge remain required.
- The 2026-11-29 Central reconciliation added five physical tables: auth.LoginAttempts, auth.CustomerSessions, payments.PaymentProviderAccounts, procurement.PurchaseOrderRevisions and payments.RefundExecutions. The current TD-13 row-level inventory contains 226 unique entries: 220 fully specified domain tables, five synchronization tables and one PayrollTrackingRecords placeholder. This includes the five approved TD-13 addendum tables, the three TD-32M inventory additions and SalesInvoiceLineAttributeSnapshots. The earlier 222-entry figure remains the historical 2026-11-29 checkpoint and is superseded for current readiness reporting by 226.
- Branch physical design remains a separate completion/reconciliation gate. TD-32D/E/G/M and shared Branch projection mappings require cross-database validation against the Central definitions.
- No EF Core entities/configurations, DDL or migrations may be generated until both physical schema packages are reconciled and explicitly approved.

This update supersedes the earlier statement that no Central physical design exists yet. The current deliverable is a reviewed draft package, not migration authorization.


## 12. Current inventory and relationship-map reconciliation — 2026-12-01

A fresh comparison of the current TD-13 table rows against TD-15–TD-23 and TD-32 identified three documentation gaps, now corrected in this reconciliation:

1. `sales.SalesInvoiceLineAttributeSnapshots` was fully specified in TD-20 §5.4 and included in the TD-32 Central/Branch projection register, but was absent from the TD-13 candidate inventory. It is now included as a Branch-authoritative immutable invoice-line child with a Central read-only projection.
2. TD-14 did not explicitly list the relationships for invoice-line attribute snapshots, Central employee sessions, delivery-shift coordinators/assignments, fulfillment exception decision lines, refund lines and refund-method exception decisions. These relationships are now added in TD-14 §15.4, preserving the database ownership and correlation boundaries defined by the detailed module schemas.
3. TD-18/TD-20/TD-21 listed several enum labels without numeric values or omitted a Domain enum value. The already implemented Branch Domain enum values are now mirrored for inventory location/batch/movement/reservation, cashier shifts/drawer transactions, invoice/payment statuses, suspended sales and returns, with matching SQL CHECK constraints; no new status policy was introduced. This was the status at the 2026-12-01 checkpoint. The numeric code registry and physical named-CHECK design mapping are now closed by TD-34 Sections 6, 17–19 and the TD-32A–TD-32M supplements; executable SQL/EF/test parity remains a separate gate.

The current inventory count is 226 unique entries: 220 fully specified domain tables, five TD-12 synchronization tables and one payroll-tracking placeholder. This count is a row-level count of all table entries in TD-13, including its reconciliation addenda. The earlier 222-entry count is retained as the historical 2026-11-29 checkpoint.

This is a documentation reconciliation only. It does not close the remaining physical design gates, approve unresolved policies, or authorize EF Core DbContexts, DDL or migrations.


## 13. Owner-approved technical gate decisions — 2026-12-01

The owner approved the consolidated technical recommendations as binding design direction. This section supersedes conflicting open-choice wording in §§7.2 and 11.2. Approval of a direction does not falsely mark its required security review, legal validation, code catalogue, implementation evidence or physical-schema reconciliation as complete.

### 13.1 Decisions approved for physical and application design

1. **Offline employee authentication:** Use a Branch-local offline verifier specifically designed for offline authentication. Never copy Central ASP.NET Identity password hashes, SecurityStamp values or reusable Central tokens into Branch. Cryptographic construction, key custody/rotation, revocation, compromise response and threat-model evidence remain mandatory security deliverables before enabling Offline login.
2. **Customer browser authentication:** Use Secure, HttpOnly and appropriately SameSite cookies for browser token transport, with CSRF protection. Refresh tokens must rotate, be stored only as hashes server-side, and support reuse detection/revocation. Exact Access/Refresh lifetimes and full revocation semantics remain a security specification gate; do not hard-code invented durations in this schema decision.
3. **Online cash-refund handover:** Retain the approved ManualDocumentOrIdentityCheck verification method; no OTP or e-signature is introduced. Record the verification method/result, handover actor, Branch, timestamp, related RefundId/OperationId and evidence reference/audit outcome. Minimize evidence collection and restrict access. Retention duration remains governed by the legally validated retention schedule.
4. **Supplier payment references:** PaymentReference uses exact, case-sensitive binary comparison through column-level Latin1_General_100_BIN2; preserve the accepted original value and reject invalid whitespace explicitly rather than silently normalizing it. The Supplier Payment PaymentMethod is the stable tinyint catalogue published in TD-17/TD-34 Section 16 and its named CHECK is specified in TD-32C Section 14. Actual DDL deployment and SQL Server verification remain implementation gates.
5. **Conversion precision:** decimal(18,6) is the canonical precision for every unit-conversion factor and immutable conversion snapshot across Central and Branch. Quantity remains decimal(18,3). The provisional decimal(18,9) values in TD-32L/TD-32M are superseded and aligned. Use the approved three-decimal quantity normalization and midpoint-away-from-zero rule; do not reuse monetary precision/rounding rules.
6. **Retention/privacy:** No retention duration is invented by this approval. Establish a data-classification retention matrix for personal, financial, audit, security, provider-event and attachment/evidence data; validate statutory periods in Jordan, access/redaction controls, archival, legal holds and deletion authorization before production rollout.
7. **Provider adapters:** Implement a separate adapter contract per provider, based on that provider's official API/webhook/signature specifications. Require compatibility tests for signatures, event schemas/versioning, retries, duplicate/out-of-order delivery, timeout ambiguity and settlement/reconciliation. Provider-account-scoped idempotency remains mandatory.
8. **POS return batch restoration:** Never reopen or add stock to a depleted, transferred or closed original batch. For an inspected sellable return, create a new Branch batch with a new Guid, accepted destination, immutable quantity and actual historical cost snapshot, preserving original invoice-line and all contributing batch-issue provenance through the return allocations and movement references. Quarantined/damaged/expired quantities remain unavailable. Batch creation, return disposition and inventory movement/balance update are one Branch transaction. TD-32G is updated accordingly.
9. **Invoice print artifacts:** Reprint from the retained immutable invoice/document version; never create a new invoice, sequence, payment or stock movement. Retain a versioned rendered artifact in managed object storage with a SHA-256 content hash and metadata linking InvoiceId, document version, locale/template version, print record and creation time. Retention duration follows the approved retention matrix; no fixed duration is invented.
10. **Reporting acceptance:** Each report requires an explicit formula, source lineage, filters, inclusion/exclusion rules, currency/quantity rounding examples, synchronization freshness semantics and reconciliation acceptance tests before implementation. Profit uses actual historical batch-cost lineage.
11. **SQL Server 2025 proof:** Require real SQL Server 2025 integration tests for constraints, filtered indexes, rowversion, idempotency, projection ordering, stock/refund/payment concurrency, restart/replay and durable recovery. EF Core InMemory is not a substitute.
12. **Branch/Central physical completion:** Complete the Branch physical package and reconcile every Central/Branch projection, ownership, source identity, status, precision, FK and synchronization boundary before final physical sign-off. No DbContext, EF configurations, DDL or migrations before both physical packages are explicitly approved.
13. **Refund exception decision cardinality:** Exactly one final Central decision per RefundMethodExceptionRequest. Enforce UNIQUE on RefundMethodExceptionDecisions.RefundMethodExceptionRequestId. A reconsideration after rejection is a new request; preserve prior request/decision history. TD-21 is updated.
14. **Store policy approver:** online.StorePolicies.ApprovedByUserId is a local Central FK to auth.Users.UserId with SQL Server ON DELETE NO ACTION (EF Core DeleteBehavior.NoAction). Application validation requires an active Employee account and the policy-approval permission. TD-22 is updated.
15. **Stable numeric code registry:** All assigned tinyint status/type/reason fields across TD-15–TD-23 have stable numeric values in TD-34 and named SQL CHECK design contracts in TD-32A–TD-32M. The 15 existing Domain enum declarations were checked against TD-34 and match; new enums remain deferred until their owning Domain modules exist. The only remaining catalogue question is `org.BranchAccessSnapshotPermissions.Effect` in TD-15: its “effective permission result” meaning is not enumerated, so no values or CHECK are invented. All other assigned values are immutable. Actual DDL/EF mapping and SQL Server test evidence remain separate gates.

### 13.2 Gate status after approval

**Design directions resolved and reflected in source documents:** conversion precision alignment; return-batch restoration; refund decision cardinality; StorePolicies actor FK; supplier PaymentReference comparison; offline/customer authentication design direction; refund evidence capture fields/direction; print-artifact versioning direction; provider-adapter contract/testing direction; reporting acceptance requirements; SQL Server test requirements; Branch/Central reconciliation requirement; stable code-registry policy.

**Still open as evidence or deliverable gates (not owner-choice questions):**

- Offline employee verifier cryptographic construction, key custody/rotation, revocation and threat-model review.
- Customer token lifetimes, revocation/reuse-detection tests and security review.
- Legally validated retention matrix, privacy/redaction and archival controls.
- Owner resolution of `org.BranchAccessSnapshotPermissions.Effect` and its closed value set.
- Automated reflection-based registry-to-Domain parity tests, actual EF/SQL CHECK implementation, Branch SQL Server integration-test coverage and SQL Server 2025 execution evidence.
- Provider-by-provider official contract compatibility tests and settlement ingestion details.
- Report-by-report formulas, examples and reconciliation acceptance evidence.
- SQL Server 2025 integration/concurrency/recovery test execution.
- Final Branch physical package and full Central/Branch projection reconciliation and owner sign-off.

The return-batch restoration decision is closed; the related SQL concurrency/lineage tests remain part of the SQL Server proof gate. Print artifact retention duration is not separately chosen; it follows the retention matrix.

### 13.3 Implementation boundary

These approvals authorize documentation and physical-design reconciliation only. They do not authorize EF Core entities/configurations, BranchDbContext, CentralDbContext, DDL or migrations. The previously approved rule remains: complete and explicitly approve every Branch physical schema group and the final Central/Branch reconciliation first. All new Classes, when implementation is later authorized, must include Arabic XML documentation.


## 14. Numeric code catalogue and physical CHECK mapping closure — 2026-12-02

The owner-approved numeric catalogue work and physical named-CHECK design mapping are complete for the assigned TD-15 through TD-23 code families. The previously unresolved Branch field `org.BranchAccessSnapshotPermissions.Effect` was closed by the owner-approved decision in TD-34 §21 (`Granted=1`, `Denied=2`), and its named CHECK contract is documented in TD-32D.

1. TD-34 Sections 2–16 provide the stable numeric registry, including the formerly incomplete TD-15, TD-17 and TD-22 catalogues.
2. TD-34 Section 6 maps the reviewed persisted code columns to their owning database, exact schema/table/column, required named CHECK and exact allowed-value predicate.
3. TD-32A through TD-32M carry the corresponding physical design contracts. Central/Branch projections preserve their source code family and meaning; the intentionally narrower Branch payment subsets remain explicit.
4. TD-34 Section 18 records the 15 existing Domain enum declarations checked against the registry. Their numeric members match; the two Branch payment enums remain intentionally narrower than the Central payment catalogues.
5. This is documentation/design evidence only. It does not assert that a SQL constraint exists in a deployed database or that EF configurations/migrations have been implemented.

### 14.1 Remaining gates

- Resolve the `org.BranchAccessSnapshotPermissions.Effect` catalogue before closing the numeric registry.
- Complete the final Central and Branch physical-schema package reconciliation against TD-13, TD-14, TD-24, TD-26 and TD-31, including every table, FK, unique/filtered index, rowversion, precision, source identity and projection boundary.
- Obtain explicit owner approval for every physical schema group and the final Central/Branch reconciliation. The 17-group work plan remains a design/approval process; this update does not approve any outstanding group.
- Only after physical approval, implement EF mappings and the two isolated DbContexts, then generate migrations.
- Add automated registry-to-Domain reflection tests and registry-to-SQL metadata tests.
- Add Branch SQL Server integration coverage and execute all named CHECK positive/negative tests on SQL Server 2025, together with concurrency, replay and projection-idempotency tests.
- Complete the outstanding security, retention, provider-compatibility and reporting evidence gates listed in Section 13.2.

The implementation prohibition in Section 13.3 remains unchanged: no BranchDbContext, CentralDbContext, EF configurations, DDL or migrations before all physical schema groups and the final Central/Branch reconciliation are explicitly approved.


## 14. Audit corrections and current numeric-code status — 2026-12-02

This addendum supersedes stale open-choice statements in earlier audit checkpoints without deleting their historical record:

1. `SupplierPaymentMethod` numeric codes and `PaymentReference` comparison policy are approved and documented in TD-32C and TD-34; actual SQL verification remains open.
2. Unit-conversion precision is approved as `decimal(18,6)` for conversion factors and immutable conversion snapshots; quantity remains `decimal(18,3)`. Earlier decimal(18,9) conflict wording is historical and superseded.
3. POS return-batch restoration and invoice print-artifact versioning directions are approved and documented in TD-32G; SQL concurrency and lineage tests remain open. Retention duration remains subject to the legally validated retention matrix.
4. Refund-method exception decisions require exactly one final decision per request, enforced by a unique request FK. StorePolicies approver is a restrictive Central FK to `auth.Users.UserId`, with Application validation for active Employee and permission.
5. Branch `org.BranchAccessSnapshotPermissions.Effect` is owner-approved as `Granted=1`, `Denied=2`; absence from the active snapshot means denied. TD-34 §21 is authoritative.
6. The current source inventory contains 19 persisted Domain enum declarations. Four declarations omitted from the former 15-entry baseline—`SalePaymentAllocationStatus`, `InventoryQuarantineReason`, `InventoryQuarantineStatus` and `InventoryDisposalRequestStatus`—are now included in TD-34 §18 and TD-35 §2. This is documentation reconciliation; no enum source code changed.
7. The current TD-37/38/39/40 data-row counts are 285/212/182/207 respectively. TD-34 §§19.7–19.8 record that all 179 registry families have at least one physical mapping row and that 208/208 numeric predicate comparisons match. Static document parity is not SQL Server execution evidence.

The implementation gates remain: final Central/Branch physical-schema reconciliation and explicit approval, automated registry-to-Domain and registry-to-SQL checks, actual Branch persistence implementation, Branch SQL Server 2025 positive/negative constraint tests, and the outstanding security, retention, provider-compatibility and report-acceptance evidence. No DbContext, EF mapping, DDL or migration is authorized by this addendum.


## 14.1 Audit status reconciliation — 2026-12-02

This addendum supersedes the unresolved-effect statement at the beginning of §14. The final Branch snapshot permission result is `Granted=1` / `Denied=2`; absence from the active snapshot means denied by default. The contract is documented in TD-34 §21, TD-15 §3.10 and TD-32D §§2.3/9. No EF mapping or SQL constraint is implemented by this documentation decision.

The Domain enum source inventory is 19, not the historical 15-entry baseline previously reported in §15. The four additional existing Branch enums are now included in TD-34 §18 and TD-35 §2. The source audit found no numeric assignment mismatch in those four declarations.

POS design questions previously listed as unresolved in TD-20 §10 items 3 and 7 have approved directions in TD-32G: restore sellable returns into a new Branch batch with historical cost and provenance; use versioned rendered invoice artifacts with SHA-256 metadata and a legally validated retention duration. The implementation and SQL Server tests remain outstanding.


## 14.2 Current status of previously superseded audit statements — 2026-12-02

This section makes the current status explicit across the historical audit trail. It supersedes the stale open-choice wording retained in §§13.1–13.2 and the former 15-enum baseline retained in earlier audit text. Those earlier paragraphs remain as historical checkpoints and must not be read as current status.

1. **Branch access snapshot permission result — CLOSED.** `org.BranchAccessSnapshotPermissions.Effect` is owner-approved as `Granted=1` and `Denied=2`; a missing permission row in the active snapshot means Denied. The named CHECK design contract is `CK_BranchAccessSnapshotPermissions_Effect_Code` with `Effect IN (1,2)`. See TD-15 §3.10, TD-32D and TD-34 §21. This is a design contract, not an implemented SQL constraint.
2. **Persisted Domain enum inventory — 19 declarations.** The former 15-entry inventory is historical and superseded. The four additional existing Branch declarations are recorded in TD-34 §18 and TD-35 §2. Their numeric members have been reconciled; no source enum implementation was changed by the documentation audit.
3. **Snapshot Domain/Application design — APPROVED.** Invoice attribute snapshots are created only at invoice completion from the Branch-local projection, keyed by SalesInvoiceLineId, and are immutable. Branch access snapshots use exact-byte canonical SHA-256 verification plus independent sender authentication, staged validation and atomic activation. Valid sessions are rebound to the new active snapshot without extending deadlines; invalid sessions are revoked atomically; permission checks use the new active snapshot. See TD-41 and the owner-approved addenda in TD-20, TD-32D and TD-32 register.
4. **Still-open implementation/evidence gates are not owner-choice questions:** BranchDbContext and Branch EF mappings; actual SQL CHECK/unique/FK implementation; Branch SQL Server integration tests; SQL Server 2025 execution evidence; automated registry-to-Domain/SQL metadata parity; offline verifier cryptography/key custody and threat-model review; customer token revocation/reuse-detection tests; legally validated retention/privacy/archival matrix; provider-specific compatibility and settlement tests; report-specific formulas and reconciliation acceptance.
5. **Physical schema approval remains outstanding.** The complete Central and Branch physical packages still require cross-document reconciliation and explicit owner approval. No DbContext, EF configuration, DDL or migration is authorized until that gate is complete.

Use the latest explicit owner-approved decision records and TD-41 for current design status. Historical statements in earlier sections are retained for audit traceability only.


## 15. Product Catalog code and media reconciliation — 2026-12-02

The owner-approved Product Catalog numeric code assignments and ProductMedia metadata are reconciled across TD-16, TD-32B, TD-34, TD-35 and TD-40:

- ProductBranchAvailabilityStatus: Permitted=1, NotPermitted=2.
- ProductBarcodeType: EAN13=1, EAN8=2, UPCA=3, UPCE=4, ITF14=5, Code128=6, GS1_128=7, QRCode=8, GS1DataMatrix=9.
- ProductMediaType: Image=1.
- ProductRequestStatus: Submitted=1, UnderReview=2, Approved=3, Rejected=4, ReturnedForCorrection=5.
- ProductRequestDecision: Approve=1, Reject=2, ReturnForCorrection=3.
- ProductMedia metadata: ContentType nvarchar(100) NOT NULL; SizeBytes bigint NOT NULL and >0; Sha256Hash binary(32) NOT NULL; OriginalFileName nvarchar(255) NULL. Image bytes remain in protected object storage.

The exact named CHECK constraints and predicates are in TD-32B §11 and TD-34 §22. TD-35/TD-40 now include these five non-Domain code families. This is documentation/design closure only: it does not claim EF mappings, SQL constraints, migrations or SQL Server execution. Product Catalog design gaps are closed for this review slice; the next detailed group is Suppliers and Procurement (TD-17 / TD-32C). The complete Central/Branch physical schema package still requires its final approval before persistence implementation.


## 16. Procurement receipt/batch relationship and physical-schema reconciliation — 2026-12-02

The Procurement review is reconciled across TD-17, TD-14, TD-32C, TD-32E and TD-34:

1. **Receipt line to inventory batch — APPROVED.** One Branch `PurchaseReceiptLine` represents one physical supplier batch and maps to zero or one `InventoryBatch`. Distinct physical batches received against the same PO line use distinct receipt lines. The Branch-local FK is `InventoryBatches(SourcePurchaseReceiptLineId, ProductId, ProductUnitId)` to the receipt-line alternate key `(PurchaseReceiptLineId, ProductId, ProductUnitId)`, with a filtered unique index on non-null `SourcePurchaseReceiptLineId`. The redundant receipt-line `InventoryBatchId` is omitted to avoid a circular FK. Central synchronized copies use GUID correlation only.
2. **PaymentReference collation — RECONCILED.** `Latin1_General_100_BIN2` is authoritative in TD-17 and TD-32C; the earlier generic “explicitly selected collation” wording is superseded.
3. **Supplier payment OtherApproved CHECK — RECONCILED.** The canonical constraint name is `CK_SupplierPayments_OtherApproved_ExternalReference_Required`, aligned with TD-32C §14.1 and TD-34 §6.1; the former alternate name in TD-32C §12 is historical.
4. **Procurement numeric catalogues — RECONCILED.** TD-34 §13 and §13.1/§16 are authoritative for the approved stable status/type values; TD-34 §6.1 records the physical named CHECK contracts. No new numeric values are introduced by this review.
5. **Remaining evidence gates.** The relationship and physical design remain documentation-level contracts. EF mappings, DDL, migrations, SQL Server FK/unique-index positive and negative tests, transactional accepted/excess quantity tests, and SQL Server concurrency evidence remain outstanding until the complete Central/Branch physical schema package is approved. Supplier invoice document retention duration remains subject to the legally validated retention/privacy matrix.

This reconciliation does not authorize DbContext, EF configuration, DDL or migration implementation.


## 14.3 POS / Sales / Returns reconciliation — 2026-12-02

The owner approved the POS reconciliation package and the following documents now agree:

- `InvoiceCancellationRequestStatus` retains its existing values `Submitted=1`, `Approved=2`, `Rejected=3` and adds `Expired=4`, `Applied=5`. Submitted means pending Central authorization; Applied is written only after Branch successfully commits the approved cancellation and all required local compensations. The invoice remains unchanged while authorization is pending.
- Each `InvoiceCancellationRequest` has exactly one final Central decision. Central enforces UNIQUE on `InvoiceCancellationDecisions.InvoiceCancellationRequestId`; reconsideration after rejection is represented by a new request, preserving history.
- TD-20 now carries the TD-32G per-quantity inspection model: `InspectedQuantity`, one outcome per inspection row, and a required `SalesReturnInspectionId` on each disposition with composite local FK to the matching return line. Cumulative inspected/disposed quantities are transactionally capped.
- A non-zero cash reconciliation difference requires `DifferenceReason`.
- Invoice numbers are allocated atomically with completed sale; failed payment attempts before completion do not consume a number, while a committed number is never reused and gaps are allowed.
- The approved new-batch return restoration policy and versioned rendered invoice artifacts with SHA-256 metadata are reflected as resolved design directions. Print retention duration remains subject to the legally validated retention matrix.

TD-34 and TD-32G carry the matching numeric CHECK predicates and physical uniqueness contract. These are documentation/physical-design reconciliations only; EF Core mappings, DbContexts, DDL, migrations and SQL Server integration evidence remain gated by final Central/Branch schema reconciliation and explicit sign-off.


## 14.5 Payments / Refunds physical reconciliation — 2026-12-03

The Payments/Refunds review closes the following documentation inconsistencies without changing the approved cash-refund policy:

- `PaymentReconciliations` is owned by Central and references the exact `PaymentProviderAccounts` row through required `PaymentProviderAccountId`; provider identity is derived through the account, with no duplicate `PaymentProviderId`.
- Settlement identity is unique on `(PaymentProviderAccountId, SettlementReference)`. A source spanning multiple accounts is represented by separate account-scoped reconciliation records.
- The physical header retains `SourceReference`, `SourcePayloadHash` (SHA-256 of exact source bytes), `SettlementTimeZoneId` and sanitized JSON `SanitizedImportMetadata`, aligned with TD-32H's import evidence contract.
- TD-14 records `PaymentProviderAccounts` → `PaymentReconciliations` as 1:N.
- Exactly one final `RefundMethodExceptionDecision` per request was already defined in TD-21/TD-14; TD-32H now explicitly states its UNIQUE request FK. The stale open-choice note in §7.2 is superseded.
- Refund policy remains cash-only, with Central approval required for cash payout when original tender included electronic payment. Split-tender allocation, cumulative caps, durable command replay and compensation remain as already approved.

Remaining gates are provider-specific adapter/settlement compatibility, ambiguous-timeout and replay tests, SQL Server concurrency/constraint evidence, and legally validated retention/privacy controls. This documentation closure does not authorize EF Core, DbContexts, DDL or migrations; final Central/Branch schema approval remains mandatory.

## 14.6 Online Orders / Customer / Loyalty / Fulfillment reconciliation — 2026-12-03

The owner-approved reconciliation closes the source-specific reservation, task cardinality, loyalty redemption and relationship inconsistencies across TD-22, TD-14 and TD-32I:

- `OrderSourceType` includes `BranchCreatedUnpaidPickup=3`, initiated by an authenticated Branch employee. `OnlineStore` reservation remains 15 minutes; the Branch-created unpaid pickup reservation/payment window is five hours. Central expiry cancels the order and issues an idempotent Branch stock-release command. Late payment cannot reactivate the cancelled order or reservation.
- Each paid order with accepted stock reservation receives exactly one `Picking` task and exactly one terminal task (`Delivery` or `Pickup`) matching its fulfillment type. Central enforces UNIQUE `(OrderId, TaskType)`; it does not enforce UNIQUE `OrderId` across all task types.
- Loyalty earning is allowed for completed, paid POS and Online sales. Offline Branch earning events remain pending until Central validates/posts them. Redemption is Online Store only; Branch POS redemption is disabled.
- TD-14 distinguishes Central-local FKs from cross-database GUID correlations for order cancellation lines, delivery dispute attempts and Branch execution task references; customer duplicate/canonical roles and one-to-one delivery details are explicit.
- TD-32I specifies Branch-local uniqueness and supporting indexes for picking sessions/lines/scans, fulfillment exceptions, delivery attempts/returns/inspections and pickup handovers.

The existing TD-22 and TD-32I table inventory is retained; no new database table is introduced. SQL Server implementation, outbox/inbox replay, reservation expiry/payment race, task cardinality and loyalty reconciliation tests remain evidence gates. This documentation closure does not authorize EF Core, DbContexts, DDL or migrations; final Central/Branch physical package reconciliation and explicit sign-off remain mandatory.


## 14.7 Operations / Maintenance / Alerts / Audit / Reporting reconciliation — 2026-12-03

The owner-approved TD-23 / TD-32J reconciliation aligns TD-13, TD-14, TD-23 and TD-32J without introducing a new business table:

1. **Expenses:** Branch ExpenseRequests expose RequestNumber, RequestRevisionNumber and a revision-specific OperationId with Branch-scoped uniqueness. Central ExpenseApprovals record the exact RequestRevisionNumber and ApprovedAmount for approved decisions. ExpenseExecutions reference ApprovedExpenseApprovalId, preserve SourceBranchId and OperationId, and are limited to one per request through UNIQUE ExpenseRequestId; request/execution replay remains idempotent. ActualAmount must equal the referenced ApprovedAmount; amount changes require a revised request revision and a new Central decision before execution.
2. **Expense documents:** Branch-originated object-storage documents retain exact-byte SHA-256, positive SizeBytes and protected references; Central holds synchronized metadata/access references.
3. **Maintenance:** MaintainableAssets use UNIQUE (BranchId, AssetCode). Assignments retain scope, allowlisted PriorityCode, reason, effective time and actor. Technician work/cost logs originate in Central; Branch operational-ready confirmation is synchronized as source evidence. Central alone performs final closure.
4. **Alerts:** AlertEvents use a unique EventKey for source-event deduplication. AlertDeliveries is an append-only per-attempt ledger with UNIQUE (AlertRecipientId, Channel, AttemptNumber), final Sent/Failed outcome and IsTerminalFailure on the exhausted final failure. A retry inserts a new attempt record; prior outcomes remain unchanged. A recipient has at most one acknowledgement (UNIQUE AlertRecipientId), with one-to-many follow-up actions.
5. **Reporting:** ReportRunRecords include report version, request/start/completion timestamps, row count, correlation ID and protected output reference/expiry metadata. Read models remain Central-only derived projections.

No new business table, payroll scope, general ledger, data warehouse, cross-database FK, EF Core entity, DbContext, DDL or migration is introduced by this reconciliation.

### Evidence gates remaining

- SQL Server 2025 tests must prove expense unique keys, one-execution-per-request, approved-amount validation/transaction boundary, alert EventKey deduplication, delivery-attempt sequence uniqueness, acknowledgement uniqueness and safe retry behavior.
- Integration tests must prove Branch-originated maintenance confirmation replay is idempotent and cannot close a request without Central review.
- Object-storage upload limits, allowed media types, retention/access controls and malware/content validation remain governed by the shared storage/security policy.
- Alert retry count, backoff, terminal delivery status and worker scheduling remain Worker configuration/implementation details.
- Audit retention duration, archival schedule, partition operations and legally required privacy/redaction rules remain production evidence/policy gates.
- Every report still requires an individually approved calculation contract, source lineage, filters, rounding and acceptance examples before implementation.


## 14.8 Inventory / Stocktake / Transfers / Quarantine / Disposal reconciliation — 2026-12-03

The owner-approved TD-32E/TD-32L/TD-32M contracts have been reconciled into TD-18 and cross-checked against TD-13, TD-14 and TD-34:

1. **Inventory base unit and conversion evidence:** All stock-bearing quantities use the Product inventory base unit. Reservation, stocktake count and recount rows preserve commercial/entered quantity, unit, BaseUnitConversionFactorSnapshot decimal(18,6) and effective timestamp. Quantity remains decimal(18,3). This closes the old precision-choice gate; conversion mapping and SQL tests remain evidence work.
2. **Stocktake freeze:** Central scope rows may have NULL ExpectedQuantitySnapshot until the exact Branch freeze acknowledgement is verified. The acknowledgement records scope and inventory snapshot hashes, status/timestamps and durable Branch operation identity. Counting starts only after the complete exact-scope snapshot is verified and committed. Blind counters never see expected quantities.
3. **Stocktake evidence and decisions:** StocktakeScopeLineBatchSnapshots preserves exact batch/location OnHand and unavailable buckets, cost, status, expiry and source balance version. StocktakeVarianceDecisionAllocations binds each decision to exact batch/location and cost basis. Partial approvals leave the unapproved remainder open. Branch applies all allocation movements/batches/balances atomically; Central never mutates Branch stock.
4. **Transfer receipt installments:** A StockTransferLine may have multiple separately authorized receipt installments. Each Branch StockTransferReceiptLine creates exactly one destination batch and one BranchTransferIn movement line. StockTransferLines no longer stores destination batch, received quantity or difference as authoritative columns; totals and differences derive from receipt-line facts.
5. **Batch provenance:** SourceStockTransferLineId remains non-unique lineage; SourceStockTransferReceiptLineId uniquely identifies an accepted receipt installment. SourceStocktakeVarianceDecisionAllocationId uniquely links a new adjustment batch to its allocation; each stocktake-adjustment movement line also carries the exact allocation GUID.
6. **Quarantine and disposal:** Partial quarantine applies to the exact batch/location quantity and does not change the whole batch status. Disposal request creation reserves quarantines atomically; Central issues one final decision per request and one decision line per request line. Branch execution lines reference the exact request and decision lines; cumulative partial disposal cannot exceed approved quantities.
7. **Replenishment and expiry policy:** ReorderPolicies are versioned by Branch/Product/base unit/optional warehouse or company-default scope. ExpiryAlertPolicies are versioned by Branch/ProductCategory/Product/default scope and include shared AlertImportance. StockIncreaseRequests remain Branch-originated optional inputs with six stable statuses; Central decisions are append-only sequenced rows and do not create stock by themselves.
8. **Numeric code parity:** Inventory status/type/reason values and named CHECK contracts are already represented in TD-34, including movement QuarantineRelease=12, StocktakeFreezeAcknowledgementStatus, TransferStatus, StockTransferBranchRole/EventType, AllocationType, CostBasisCode, quarantine/disposal and stock-increase request/decision codes. No new numeric code family is introduced by this reconciliation.

The documentation-level logical/physical reconciliation is closed for this group. Remaining evidence gates include SQL Server 2025 tests for exact-scope freeze, scope overlap, count/recount idempotency, variance allocation atomicity/partial remainder, transfer partial receipt and duplicate replay, quarantine/disposal concurrency, source-projection ordering, and balance/ledger reconciliation. Branch/Central EF mappings, DDL and migrations remain prohibited until all schema groups are reconciled and both complete physical packages receive final explicit approval.

## 14.9 Whole-package schema readiness checkpoint — 2026-12-03

This checkpoint supersedes earlier historical readiness wording in §§7–14 that still described individual module reconciliations as pending. The current owner-approved module-level design closures are recorded in the addenda for Product Catalog, Procurement, Pricing/Promotions, POS/Sales/Returns, Payments/Refunds, Online/CRM/Fulfillment, Operations/Maintenance/Alerts/Audit/Reporting and Inventory/Stocktake/Transfers/Quarantine/Disposal. Their logical/physical document reconciliation is complete at the module level; their implementation evidence remains separate.

### Current document baseline

- TD-13 contains 226 unique table entries: 220 fully specified domain tables, five TD-12 synchronization tables and one intentionally deferred PayrollTrackingRecords placeholder.
- TD-32A–TD-32M contain the module physical mappings and Central/Branch ownership/projection contracts. TD-14 records the logical relationship map; TD-26 defines the SQL Server/EF Core standards; TD-31 records owner-approved implementation contracts.
- TD-14 covers all 221 domain-table entries through relationship rows or explicit deferred-scope notes; the five TD-12 synchronization infrastructure tables remain governed by TD-12 rather than ordinary business FK relationships. The confirmed-order relationship is Orders → OrderReservations 1:1, with source-specific 15-minute/5-hour expiry; StockIncreaseRequests → StockIncreaseRequestDecisions is 1:0..N.
- TD-34 covers 19 existing persisted Domain enum declarations and 182 registry family labels. TD-37/38/39/40 contain 285/212/182/207 data rows. TD-39 maps all 182 labels to at least one TD-38 physical mapping row after 11 explicit label aliases; TD-40 reports 207/207 numeric predicate-set matches. TD-35's stale wording that described already specified Product/POS/Payment CHECK names as merely proposed or unspecified has been corrected.
- These counts and comparisons describe documentation only. They do not establish that EF configurations, deployed SQL constraints, trusted CHECK constraints, indexes or migrations exist or have passed SQL Server tests.

### Remaining gates before EF Core and migrations

1. **Final whole-package reconciliation:** verify all 226 inventory entries against their physical owner and definitions; reconcile every TD-14 relationship, same-database FK, cross-database correlation, unique/filtered index, CHECK predicate, precision, rowversion, delete behavior, projection source identity, synchronization contract and transaction boundary across Central and Branch.
2. **Explicit final owner sign-off:** approve the complete Central physical package and the complete Branch physical package together with the cross-database projection boundary. Approval of individual module groups does not silently substitute for this final package approval.
3. **Automated code parity:** implement registry-to-Domain reflection tests and registry-to-SQL metadata checks; verify SQL CHECK constraints are enabled and trusted.
4. **SQL Server 2025 evidence:** implement the required Branch persistence boundary and run positive/negative constraint, concurrency, idempotency, projection-ordering, replay, restart and durable-recovery tests against SQL Server 2025. EF Core InMemory is not a substitute.
5. **Security and production evidence:** close offline credential-verifier cryptography/key custody/threat model; customer token lifetime/revocation/reuse detection; provider-specific callback and settlement compatibility; legally validated retention/privacy/archival matrix; object-storage validation/access controls; Worker retry/backoff configuration; and report-specific formulas, source lineage and acceptance examples.

The documentation-level module reconciliation is complete, but the final whole-package approval and implementation/evidence gates are not. Until gates 1 and 2 are complete and explicitly approved, do not create/complete CentralDbContext or BranchDbContext, EF entity configurations, DDL or migrations. After that approval, implement the two isolated contexts and module configurations, then generate separate Central and Branch initial migrations and validate them against SQL Server 2025.



## 14.10 Branch evidence-source ownership clarification — Expenses and Maintenance — 2026-12-03

The table ownership labels are clarified to match the existing TD-23 source contracts and TD-32J physical mapping; no business table or workflow is added:

1. **Expense documents:** `operations.ExpenseRequestDocuments` is Branch-originated metadata associated with the Branch-local `ExpenseRequests` row. File bytes remain in managed object storage. Central stores the synchronized metadata/reference copy under the same `ExpenseRequestDocumentId`, linked locally to the Central request projection. Both copies preserve the exact-byte SHA-256, positive SizeBytes, validated media type and protected storage reference.
2. **Maintenance work logs:** Central remains authoritative for technician work descriptions, reports and costs. The Branch-side `maintenance.MaintenanceWorkLogs` copy/projection carries only Branch-originated operational-ready confirmation evidence under the same `MaintenanceWorkLogId`: `BranchOperationalConfirmation`, `ConfirmedByEmployeeId`, `ConfirmedAtUtc`, `ConfirmationOperationId` and `ConfirmationNotes`. Central synchronizes this evidence idempotently and retains the complete technician-work authority. Branch confirmation does not close the request; Central alone performs final review and closure.
3. **No new table or cross-database FK:** the existing `ExpenseRequestDocuments` and `MaintenanceWorkLogs` table identities are reused in their respective source/projection boundaries. Each database enforces only its local parent relationships; cross-database identity remains GUID correlation.

TD-13 and the TD-32 Central/Branch implementation register now explicitly list the Branch source copies and Central synchronized projections. The final row-by-row package audit must still verify the exact local FK/alternate-key/index shape for these copies against TD-23/TD-32J. This clarification does not authorize EF mappings, DbContexts, DDL or migrations.



## 14.11 POS Central history-projection inventory reconciliation — 2026-12-03

TD-20 §2 defines immutable Central history for Branch-owned POS facts, but the earlier TD-32G §8 and TD-32 register §3.6 named only the invoice header/line/attribute-snapshot subset. The physical ownership register is now aligned to the full TD-20 placement contract:

- Central synchronized history: CashierShifts, CashDrawerTransactions, CashDrawerReconciliations, SalesInvoices, SalesInvoiceLines, SalesInvoiceDiscounts, SalesInvoiceLineAttributeSnapshots, SalesInvoiceBatchIssues, CompositeSaleComponentIssues, SalePaymentAllocations, SalesReturns, SalesReturnLines, SalesReturnBatchAllocations, SalesReturnInspections, SalesReturnDispositions and ExchangeLinks.
- Central review copy: Branch-originated InvoiceCancellationRequests.
- Central-owned decisions: InvoiceCancellationDecisions and SalesReturnExceptionDecisions.
- Branch-only: SuspendedSales, SuspendedSaleLines, InvoiceSequences and InvoicePrintRecords.

The synchronized history contract preserves SourceBranchId and SourceRecordId with a unique source-identity key. Any FK between projected parent/child rows is local to Central; no cross-database FK or second editable authority is introduced. TD-32G now states that exact per-table projection columns, alternate keys and local FK tuples remain part of the final row-by-row Central/Branch physical package audit; this update does not claim that every such projection shape has already been fully specified or tested.

This is an ownership/register reconciliation only. It adds no business table, Domain enum, numeric code or application behavior and does not authorize EF Core, DbContexts, DDL or migrations.



## 14.12 Identity device/session projection naming clarification — 2026-12-03

The Central/Branch ownership is unchanged; the inventory labels now name the actual Branch projection tables to avoid implying same-named mirrors:

- Central `org.RegisteredDevices` remains authoritative. Branch stores only the approved snapshot-scoped device fields in the separate `org.BranchAccessSnapshotDevices` table.
- Central `org.EmployeeSessions` remains authoritative for Central session/revocation records. Branch stores its minimal Offline session state in the separate `org.BranchEmployeeSessions` table.
- No Branch copy of Central device master/session rows is created under the same table name. Branch tables retain only approved GUID correlations and minimal validation/session fields; no Central password hash, security stamp, reusable token or full employee directory is copied.
- TD-32D defines the Branch table shapes and TD-14 the local snapshot relationships. Central authority remains with TD-32A/TD-15.

This is a naming/ownership clarification only. It introduces no new table or credential design; the offline verifier cryptography/key-custody security gate remains open. It does not authorize EF mappings, DbContexts, DDL or migrations.


## 14.13 Physical CHECK source-manifest audit correction — 2026-12-03

A source-level audit compared every TD-37 manifest constraint name against its current TD-32 source document. One stale manifest row was found in the Procurement source: it retained the superseded name `CK_SupplierPayments_PaymentMethod_OtherRequiresReference`, although TD-32C §12 and §14.1 define the canonical conditional constraint as `CK_SupplierPayments_OtherApproved_ExternalReference_Required`. The canonical constraint was already represented by its current source row; the stale historical alias was therefore removed from TD-37 rather than counted as a second current constraint occurrence.

The corrected static manifest contained 211 source-reference rows and 195 distinct current constraint names before the Procurement physical-mapping additions in §14.15. TD-38 remains at 208 physical code-family mappings, TD-39 at 179 covered registry families, and TD-40 at 208 predicate comparisons. All 211 remaining TD-37 constraint names were found in their respective current source documents during this audit. This is a documentation-index correction only; it does not alter any physical predicate, business rule, SQL object or migration, and it does not replace the final whole-package Central/Branch audit or owner sign-off.


## 14.14 Inventory and relationship source-coverage audit — 2026-12-03

A static source-coverage pass was performed against the current branch:

1. TD-13 contains 226 unique schema-qualified table names. Each of the 226 names is present in TD-14's logical relationship document; no inventory table name was absent from the relationship source.
2. The table-name cross-check covered TD-12, TD-15–TD-23 and TD-32A–TD-32M. A supplement-only scan initially surfaced names whose detailed definitions are intentionally carried by the original module schemas rather than repeated in every physical supplement. The follow-up located the procurement definitions in TD-17 (including SupplierProductIdentifiers, SupplierProductPrices, PurchaseRequestLines, SupplierInvoiceLines and PurchaseOrderRevisions) and the disposal definitions in TD-18 (request, decision and execution line tables). These are not missing-table findings.
3. TD-37 was checked against its 12 current TD-32 source documents. After removal of the superseded Procurement constraint alias recorded in §14.13, all 211 current manifest constraint names were found in their respective source documents.
4. The current static code-design crosswalk remains TD-38 = 208 physical mappings, TD-39 = 179 registry families and TD-40 = 208 numeric predicate comparisons. These counts establish document coverage/value-set parity only.

**Scope limitation:** This pass verifies inventory-name coverage and source-reference presence. It does not yet constitute the required exact row-by-row audit of every physical column, nullability, PK/alternate key, local FK tuple, unique/filtered index, CHECK predicate, precision, rowversion, delete behavior, synchronized projection key, or transaction boundary. The final Central/Branch owner sign-off and all implementation/security evidence gates remain open. No EF mapping, DbContext, DDL or migration is authorized by this audit.


## 14.15 Procurement physical table-mapping closure — 2026-12-03

The whole-package table-name pass was corrected to include all Central inventory physical supplements TD-32A–TD-32M, including TD-32L. The three disposal child tables (`InventoryDisposalRequestLines`, `InventoryDisposalDecisionLines` and `InventoryDisposalLines`) were already physically mapped in TD-32L §3.4 and its disposal workflow subsections; they were false positives from the earlier subset scan. `PurchaseOrderRevisions` was already mapped in TD-32C §10.3.

The remaining four actual physical-shape gaps were `procurement.SupplierProductIdentifiers`, `procurement.SupplierProductPrices`, `procurement.PurchaseRequestLines` and `procurement.SupplierInvoiceLines`. Their physical column lists, local key/FK rules, uniqueness/effective-period behavior, ownership and transaction boundaries have now been added to TD-32C §15 from the approved TD-17 source definitions. Seven corresponding named typed-value/quantity CHECK contracts were added to TD-32C §15, indexed in TD-36 §5 and added to TD-37 with exact source lines. These checks are not numeric code families and do not change TD-34.

TD-37 contained 218 source-reference rows and 202 distinct current constraint names before the additional Procurement mappings in §14.16; TD-38/39/40 remain 208/179/208 rows. The Procurement table-shape omissions identified in this pass are closed at the documentation level. This does not close the exact row-by-row audit of every column/key/FK/index/precision/projection/transaction boundary across all 226 tables, and does not authorize EF Core, DbContexts, DDL or migrations.


## 14.16 Remaining Procurement table mappings — 2026-12-03

A second pass across the complete TD-17 Procurement schema found four further physical table shapes that were defined in TD-17 but not explicitly mapped in TD-32C: `procurement.SupplierContacts`, `procurement.SupplierProductTerms`, `procurement.PurchaseOrderLines` and `procurement.SupplierInvoiceDueDates`. Their physical column lists, ownership, keys/indexes, effective-period and immutable-snapshot rules have now been added to TD-32C §15.6–§15.9. `PurchaseOrderRevisions` remains covered by TD-32C §10.3.

Six named typed-value CHECK contracts were added for the new mappings and indexed in TD-36 §5.1 and TD-37. TD-37 now contains 224 source-reference rows and 208 distinct current constraint names; TD-38/39/40 remain 208/179/208 rows. These additions do not create new numeric code families. The Procurement table-shape coverage is now complete against TD-17's table inventory at the documentation-mapping level; the remaining global physical row-by-row audit across all modules is still open.


## 14.17 Product Catalog and Refund physical mapping closure — 2026-12-03

The full TD-13 table-name scan against TD-12 and TD-32A–TD-32M initially left two Product Catalog tables and one payment table without explicit physical table shapes:
- `catalog.ProductUnitConversions` and `catalog.CompositeProductComponents` are now mapped in TD-32B §13, including their composite ProductUnit FKs, effective-dated uniqueness, precision, rowversion, positive/different-product checks and cycle-prevention responsibility.
- `payments.RefundLines` is now mapped in TD-32H §15.1, including its local Refund FK, optional source-line correlation, quantity/amount checks and parent/child financial reconciliation.

TD-21 §5.3 explicitly reserves `payments.RefundAttempts` for a future provider-initiated reversal use case and excludes it from the approved cash-only customer refund workflow. TD-32H §15.2 now makes this exclusion explicit: no initial physical table, EF entity or migration is to be created without a separately approved provider-refund use case. It is therefore an intentional scope exclusion, not an unaddressed physical table.

Eight new named CHECK constraints were added to TD-32B/TD-32H, indexed in TD-36 §5.2 and TD-37. TD-37 now contains 232 source-reference rows and 216 distinct current constraint names; TD-38/39/40 remain 208/179/208 rows. The TD-13-to-TD-32 table-name scan now has explicit physical mappings for every in-scope table name; RefundAttempts is the documented reserved exception. This is a name/shape coverage checkpoint only, not the final row-by-row verification of all fields, keys, FK tuples, indexes, delete rules, precision, rowversion and transaction boundaries. Whole-package sign-off and implementation evidence remain open.

## 14.18 Source-column parity check for newly completed mappings — 2026-12-03

A field/type parity comparison was run between the detailed source definitions and the physical supplements for eleven newly completed table mappings:
- TD-17 → TD-32C: SupplierContacts, SupplierProductTerms, SupplierProductPrices, SupplierProductIdentifiers, PurchaseRequestLines, PurchaseOrderLines, SupplierInvoiceLines and SupplierInvoiceDueDates.
- TD-16 → TD-32B: ProductUnitConversions and CompositeProductComponents.
- TD-21 → TD-32H: RefundLines.

All 11 tables have matching source/physical column counts, no missing or extra columns, and no SQL type mismatches in the compared column lists. The pass also caught and corrected two price predicates that had been made stricter than the detailed source contract: SupplierProductPrices.UnitPurchasePrice and PurchaseOrderLines.UnitPurchasePrice are non-negative (`>= 0`), not strictly positive. SupplierProductIdentifiers.RowVersion was added to match TD-17. TD-36 and TD-37 were updated to use the corrected named constraints and exact current TD-32C source-line numbers.

The corrected Procurement manifest rows now match their physical source lines; all 21 newly introduced CHECK names are present in both TD-36 and TD-37. TD-37 remains at 232 source-reference rows / 216 distinct constraint names. This parity pass covers the eleven newly mapped tables only; it is not a substitute for the remaining full-package relationship/index/projection/transaction review.

## 14.19 TD-14 relationship reconciliation — 2026-12-03

TD-14 §19 now explicitly records the physical relationships added in TD-32B/TD-32C/TD-32H: Product-to-SupplierProductTerms; composite ProductUnit links for SupplierProductPrices and optional SupplierProductIdentifiers; Product/ProductUnit links for PurchaseRequestLines, PurchaseOrderLines and SupplierInvoiceLines; PurchaseOrderRevisions and its current-revision composite pointer; and Refunds-to-RefundLines. The previously open directed ProductUnitConversion question is marked resolved against TD-16/TD-32B. TD-14 also distinguishes RefundAttempts as a reserved proposal with no initial physical table/FK.

The remaining relationship risks are now explicit: invoice-match tolerance values remain unapproved and must not be inferred; exact per-row projection/key/version verification and complete FK delete-behavior verification remain part of the final physical audit. TD-14 §19.2 records the current sequence through full package approval before persistence implementation.


## 14.20 Identity and Branch access FK delete-behavior audit — 2026-12-03

A focused physical review of TD-15/TD-32A and TD-32D found that the shared TD-26 NO ACTION default governed several Identity and snapshot relationships, but the individual relationship matrix was not consistently explicit. The exact local FK delete actions are now enumerated in TD-32A §14.6 (Central Identity/Organization) and TD-32D Appendix A (Branch access snapshots).

- All enumerated local FKs use SQL Server ON DELETE NO ACTION; future EF Core configurations must set DeleteBehavior.NoAction explicitly rather than inheriting cascade behavior from required relationships.
- Central actor FKs retain their approved nullability and actor-kind rules; nullable UserId/DeviceId references remain nullable.
- Branch snapshot employee, permission, device and session history is retained; Central GUIDs in Branch remain correlations, never cross-database FKs.
- This closes only the documentation-level delete-action mapping for Identity/Organization and Branch access snapshots. It does not verify all other module FKs, generated SQL, deployed constraints or migration behavior.

The global row-by-row audit remains open for the other Central/Branch modules, including composite FK tuple parity, unique/filtered indexes, CHECK predicates, precision, rowversion, projection keys/versions and transaction boundaries. No persistence implementation gate is changed.

## 14.21 Product Catalog FK delete-behavior audit — 2026-12-03

The Product Catalog structural relationship matrix has been reconciled against TD-14 §§2/15, TD-16 and TD-32B. The local FK relationships for categories, products, branches, brands, countries, barcodes, units/conversions, composite components, attribute definitions/values, media and product requests now explicitly carry SQL Server `ON DELETE NO ACTION` / EF Core `DeleteBehavior.NoAction` in TD-32B §14. The same rule applies independently to Central authority rows and Branch-local read-only catalogue projections where both sides are persisted locally.

The audit preserves the existing distinction between local FKs and cross-database correlation GUIDs: Branch-origin ProductRequest Branch/Employee/Category references are not cross-database FKs; Central received-copy references are local Central FKs. Optional references remain nullable. Actor columns are explicitly left for the separate actor-reference/nullability reconciliation rather than being inferred from generic audit semantics.

This closes the documentation-level delete-action mapping for the Product Catalog structural relationships only. It does not close the global FK audit for Procurement, Pricing, Inventory, POS, Payments, Online/CRM/Fulfillment, Operations/Audit or synchronization, nor does it verify generated SQL, deployed constraints or migration behavior. The whole-package row-by-row audit, explicit final Central/Branch owner sign-off and all implementation/evidence gates remain open. No persistence implementation gate is changed.


## 14.17 Procurement FK delete-behavior audit — 2026-12-03

TD-32C §16 now enumerates the Procurement local FK relationships that are explicitly defined by TD-17, TD-14 and the linked Branch receipt/batch provenance contract. The approved delete action for each enumerated FK is SQL Server `ON DELETE NO ACTION`, with explicit EF Core `DeleteBehavior.NoAction`; no Procurement FK uses cascade, set-null or set-default. Optional FKs remain nullable but still use NO ACTION when a referenced row exists. The rule preserves supplier/product master references, request and decision history, approved PO/revision snapshots, receipt and invoice evidence, three-way matching, supplier payments/allocations, supplier returns/events/settlements and inventory-batch provenance.

The audit explicitly separates local FKs in Branch and Central synchronized copies from cross-database GUID correlations. It does not infer actor FKs to Identity/Employee/Branch tables from column names alone. Supplier/branch/employee IDs and exceptional approval/order references remain correlations unless an approved physical relationship matrix explicitly defines a same-database FK. This closes the Procurement delete-action documentation slice only; it does not close the global 226-entry row-by-row audit or authorize EF Core mappings, DbContexts, DDL or migrations.



## 14.22 Pricing and Promotions FK delete-behavior audit — 2026-12-03

TD-32F §13 now records the local Pricing/Promotions FKs explicitly defined by TD-19, TD-14 and the approved quota contract. The enumerated local relationships use SQL Server `ON DELETE NO ACTION` and require explicit EF Core `DeleteBehavior.NoAction`. Published price/promotion definitions, child conditions/rewards/coupons, issued quotas and redemption history are retained; reversals are compensating state transitions, not physical deletion.

The addendum distinguishes local relationships in Branch/Central copies from cross-database publication/quota GUID correlations. It does not infer FKs for polymorphic transaction IDs or generic customer/branch/actor columns solely from their names. Exact local projection keys and optional FK presence remain part of the final row-by-row package audit. This closes only the Pricing/Promotions delete-action documentation slice and does not authorize EF Core, DbContexts, DDL or migrations.


## 14.23 POS / Sales / Returns FK delete-behavior audit — 2026-12-03

TD-32G §18 now enumerates the POS / Sales / Returns same-database FKs explicitly supported by TD-20, TD-32G and the POS relationship map in TD-14. The enumerated Branch-local relationships use SQL Server `ON DELETE NO ACTION` and require explicit EF Core `DeleteBehavior.NoAction`; no enumerated POS FK uses cascade, set-null or set-default. Optional invoice/line relationships remain nullable while retaining NO ACTION when populated. The audit includes invoice/shift and drawer history, suspended carts, invoice lines and attribute/discount snapshots, batch issues, payment allocations, cancellation requests, return lineage/inspection/disposition, exchanges, refund cash execution, and the approved invoice-scoped basket-discount composite FKs.

The review distinguishes local constraints from cross-database GUID correlations and does not infer actor, payment-method, payment-transaction or Central-projection FKs solely from column names. Central cancellation decisions reference the Central-local request review copy; Central projection FKs are limited to explicitly defined local parent-child relationships, with remaining projection tuple parity still subject to the final row-by-row audit. Historical POS/return/refund evidence remains retained; corrections use compensating workflows.

This closes only the documentation-level POS / Sales / Returns delete-action slice. It does not verify generated SQL, deployed constraints, EF Core mappings, full Central projection parity or SQL Server concurrency tests, and it does not authorize DbContexts, DDL or migrations. The global 226-entry reconciliation and explicit final Central/Branch owner sign-off remain open.



## 14.24 Payments & Refunds FK delete-behavior audit — 2026-12-03

TD-32H §16 now enumerates the same-database Payments & Refunds foreign keys explicitly supported by TD-21, TD-32H and TD-14. The listed provider/account, payment-attempt, reconciliation, refund-line, same-database original-payment, refund-exception decision and Branch refund-execution relationships use SQL Server `ON DELETE NO ACTION` and require explicit EF Core `DeleteBehavior.NoAction`. Optional FKs remain nullable and retain NO ACTION when populated; provider accounts are deactivated rather than deleted after dependent history exists.

The audit preserves channel ownership and database boundaries: Branch POS transactions/refunds remain Branch-authoritative; Central online transactions, provider events and reconciliation remain Central-authoritative; Central POS copies are immutable projections. Online RefundId/command references, Branch-to-Central account IDs, external provider references, polymorphic source-line IDs and other cross-database identifiers remain correlation values, never cross-database FKs. Branch RefundExecutions has a local NO ACTION FK to CashDrawerTransactions; ExecutedByEmployeeId is a Central Employee GUID correlation validated against the active Branch access snapshot/session, not an FK, because Branch has no org.Employees master table. RefundAttempts remains an intentional initial-schema exclusion.

This closes only the documentation-level Payments & Refunds delete-action slice. It does not close the global 226-entry row-by-row audit, verify generated SQL/deployed constraints/provider integration/SQL Server concurrency, or authorize EF Core mappings, DbContexts, DDL or migrations. Final Central/Branch projection reconciliation and explicit owner sign-off remain open.


## 14.25 Whole-package inventory name-coverage checkpoint — 2026-12-03

A static name-presence comparison was run against the current approved TD-13 inventory and the physical-design source documents TD-12 and TD-32A–TD-32M. All 226 unique table names in TD-13 were found in at least one of those physical-design documents. A second exact-name comparison confirmed that all 226 inventory table names are mentioned in TD-14; the five synchronization infrastructure tables remain physically governed by TD-12 rather than being treated as ordinary business-table FK groups.

This result closes only the inventory-name coverage check: no TD-13 table entry is absent by name from the current physical-design document set or the logical relationship document. It does not prove that each mention contains a complete table definition, nor that every column, SQL type, nullability rule, PK/alternate key, local FK tuple, unique/filtered index, CHECK predicate, precision, rowversion, delete action, projection identity/version, synchronization contract or transaction boundary is correct and mutually consistent. In particular, name-presence matching is not a substitute for the required row-by-row physical audit.

The next reconciliation work remains the detailed Central/Branch comparison of each table definition and its constraints against TD-13, TD-14, TD-15–TD-23, TD-26, TD-31 and TD-32A–TD-32M, recording every verified item, discrepancy and unresolved decision. Final whole-package reconciliation and explicit owner sign-off of both physical packages remain mandatory. No EF Core mapping, DbContext, DDL or migration is authorized by this checkpoint.

## 14.26 Identity and Organization cross-document reconciliation — 2026-12-03

A targeted design-consistency pass compared the Identity/Organization inventory and relationships in TD-13 §3.1 and TD-14 §2 with TD-15, TD-29, TD-32A and TD-32D. The following authority and parity points were verified at the documentation level:

- Central Identity remains one `auth.Users` store with required `AccountType`; `org.Employees` and `crm.Customers` are separate profile tables with unique required `UserId` references. The accepted exclusivity boundary is Application Layer validation plus atomic account/profile creation. TD-29 and TD-32A supersede the older TD-15 §4.4 proposal for a database-enforced cross-table XOR mechanism; no XOR CHECK, trigger or subtype registry is part of the approved design.
- Employee role membership is persisted by `auth.UserRoles` against the single existing `org.Roles` Identity/business catalogue. The optional `auth.UserClaims`, `auth.UserLogins`, `auth.UserTokens` and `auth.RoleClaims` tables remain excluded from the first release. The approved Central Identity inventory is `auth.Users`, `auth.UserRoles`, `auth.LoginAttempts` and `auth.CustomerSessions`; employee sessions remain in `org.EmployeeSessions`.
- TD-32D supplies the later-approved Branch extensions `org.BranchAccessSnapshotDevices` and `org.BranchEmployeeSessions`, alongside the Branch snapshot and runtime-policy projections. Central identifiers in Branch projections remain GUID correlations, not cross-database FKs.
- The employee-session design retains the Employee/User composite consistency relationship and the Device/ActiveBranch composite relationship. Branch-local employee sessions reference the local access snapshot; snapshot employee/device/permission content is validated as part of the approved atomic activation contract.
- The documented 30-minute idle boundary and independent 24-hour Central-verification/Offline boundary remain distinct. The Branch snapshot activation contract preserves session identity and deadlines when rebinding eligible sessions and revokes ineligible sessions atomically.

The review found one stale authority statement in TD-15 §4.4 and one missing cross-reference for the later Branch table extensions. TD-15 has now been corrected to mark the former XOR proposal as superseded and to identify TD-32D as the authoritative source for the Branch device/session extensions. These are documentation traceability corrections; they do not change the approved schema design.

This pass is a focused cross-document consistency review, not proof of generated SQL or deployed constraints. The offline credential-verifier cryptographic design/threat review remains open, as do the exact customer token format/claims and access/refresh lifetimes. No EF Core mappings, DbContexts, DDL, migrations, runtime behavior or implementation authorization are created by this review. The whole-package row-by-row audit and final Central/Branch owner sign-off remain mandatory.


## 14.27 Detailed-schema / physical-contract parity checkpoint — 2026-12-03

Following the inventory-name coverage checkpoint in §14.25, targeted documentation reconciliation was completed and merged through PRs #187–#198. These changes bring canonical detailed schemas and relationship/physical supplements into closer parity with already approved decisions; they do not create new business scope or authorize persistence implementation.

Merged reconciliation outcomes:

1. **Identity and Branch access (PR #187):** TD-15 now carries the approved role Identity fields and normalized-name uniqueness, employee-session activity timestamp and independent idle/offline boundaries, registered-device/active-Branch composite key, and Branch access-snapshot Central-verification timestamp/24-hour ceiling.
   PR #198 also marks the obsolete TD-15 §4.4 database-enforced Employee/Customer XOR proposal as superseded by the approved unified Identity/profile-exclusivity contract, and clarifies TD-32D authority for Branch access-device snapshots and Branch-local employee sessions.
2. **Product Catalog (PR #188):** TD-16 explicitly carries the approved effective-period CHECK predicates for product-unit conversions and composite-product components.
3. **Procurement (PR #189):** TD-17 now states the exact supplier term/price/identifier checks and indexes, positive request/order/invoice quantities, non-negative monetary amounts, product/unit composite FKs and positive supplier-invoice due amounts.
4. **Pricing and Promotions (PR #190):** TD-19 includes the full PromotionUsageQuotas and CouponUsageQuotas table contracts and PromotionVersions effective-period validation. TD-32F now consistently defines quota uniqueness by scope plus ValidFromUtc regardless of status, preserving revoked/exhausted history.
5. **POS / Sales / Returns (PR #191):** TD-20 includes the full invoice-scoped SalesInvoiceDiscountLineAllocations table, composite FKs, deterministic allocation, exact aggregate reconciliation and immutable return-use contract.
6. **Payments and Refunds (PR #192):** TD-21 includes PaymentProviderAccounts and Branch RefundExecutions table definitions, provider-account/environment integrity and refund-line checks.
7. **Online / CRM / Fulfillment (PR #193):** TD-22 now records the Branch picking, scan, failed-return, inspection and pickup-handover indexes/uniqueness from TD-32I.
8. **Operations / Maintenance / Alerts / Reporting (PR #194):** TD-23 now records the approved unique/idempotency indexes and row-local CHECK constraints from TD-32J.
9. **Online and Loyalty index parity (PR #195):** TD-22 records the approved Central/Branch index matrix. TD-32I now references the actual LoyaltyPointLots.EarnedAtUtc column and the full LoyaltyPointLotAllocations unique key including AllocationType.
10. **Refund employee identity boundary (PR #196):** TD-21, TD-32G, TD-32H and this review now consistently treat Branch RefundExecutions.ExecutedByEmployeeId as a Central Employee GUID correlation validated against the authenticated Branch session and active access snapshot. It is not an FK because Branch has no org.Employees master/projection table. CashDrawerTransactionId remains the local FK. Central consumes the Branch acknowledgement through the Refund workflow; there is no separate Central RefundExecutions table.

PR #197 has also merged, adding the basket-discount allocation and refund-employee correlation rows to TD-14. The relationship map now explicitly reflects both invoice-scoped composite FKs for SalesInvoiceDiscountLineAllocations and the Branch EmployeeId correlation/no-FK boundary.

This checkpoint records documentation parity only. It does not prove generated SQL, deployed constraints, EF Core mappings, DbContexts, migrations, runtime behavior, or SQL Server 2025 concurrency/integration evidence. The global row-by-row reconciliation across all 226 inventory entries, exact Central projection parity, local FK/index/CHECK/precision/rowversion verification, cross-database transaction boundaries and explicit final owner sign-off of both complete physical packages remain mandatory before implementation.

## 14.28 Procurement inventory placement and relationship reconciliation — 2026-12-03

A targeted comparison of TD-17 and TD-32C against the TD-13 module inventory and TD-14 relationship map found that `procurement.SupplierProductIdentifiers` was already present in TD-13, but had been placed under the Product Catalog subsection rather than Suppliers and Procurement. Its inventory row has been moved to TD-13 §3.3 without changing the 226-entry inventory count. `procurement.SupplierPaymentAllocations` was already recorded in the TD-13 TD-32 reconciliation addendum (§6); its absence from the main §3.3 list is therefore not a missing inventory entry, and no duplicate row has been added.

TD-14 already contains the PurchaseOrderRevisions relationship in §15 and the SupplierPaymentAllocations relationships in §15. The three SupplierProductIdentifiers relationships were not explicit and have now been added: Supplier → SupplierProductIdentifiers, Product → SupplierProductIdentifiers, and the optional composite ProductUnit relationship `(ProductId, ProductUnitId)` which ensures the unit belongs to the same product. The physical mapping and key semantics remain those already approved in TD-17 and TD-32C §15.1.

This is an inventory placement and relationship-documentation correction only. It does not add a table, change the 226-entry inventory count, change approved table shapes or business rules, or authorize EF Core mappings, DbContexts, DDL, migrations or deployment. The global row-by-row Central/Branch reconciliation and final owner sign-off remain open.

## 14.29 Procurement FK matrix Markdown correction — 2026-12-03

A focused format scan of TD-32C §16.2 found one literal backslash-n sequence between two table rows. It prevented the `auth.Users` → `PurchaseOrderRevisions` actor-FK row from rendering as a separate Markdown table row. The literal sequence has been replaced with a real line break; the row content and approved FK/delete-action semantics are unchanged. No schema, key, delete action, actor boundary or implementation decision changed.

This is a documentation formatting correction only. It does not create EF Core mappings, DbContexts, DDL, migrations or deployed SQL constraints. The Procurement row-by-row review and final whole-package Central/Branch reconciliation remain open.

## 14.30A Supplier return line references to Central inventory projections — historical finding, closed by TD-32C §20.2 — 2026-12-03

A targeted comparison of TD-17 §8.1, TD-32C §§16.2–16.4 and TD-32L §3.1 identified an unresolved physical-reference boundary for the Central synchronized copy of `procurement.SupplierReturnLines`:

- TD-17 describes `InventoryBatchId` as a Branch batch GUID with a local FK to the Branch batch and to a Central inventory projection only where that projection exists.
- TD-32L defines a Central `inventory.InventoryBatches` projection with a Central-generated `CentralInventoryBatchId`, while preserving the Branch source GUID in `SourceRecordId` and enforcing `(SourceBranchId, SourceRecordId)` uniqueness plus same-Branch/product/unit alternate keys.
- TD-32C §16.2 explicitly lists the Branch-local FK from `inventory.InventoryBatches` to `SupplierReturnLines.InventoryBatchId`, but does not define the corresponding Central-local FK or its exact key tuple. TD-32C §§16.3–16.4 leave Central projection references conditional and do not resolve whether the Central return-line copy uses a GUID correlation only or a local FK to the Central inventory projection.
- The corresponding Central-local ProductId/ProductUnitId FK policy for synchronized SupplierReturnLines is also not explicitly enumerated in TD-32C §16.2, although the Central catalogue exists.

**Closure update 2026-12-13:** This historical finding was resolved by the owner-approved TD-32C §20.2 mapping and TD-32L §§3.1/20. The Central synchronized return line now uses the Central-local composite FK `(SourceBranchId, InventoryBatchId, PurchaseReceiptLineId, ProductId, ProductUnitId)` to the Central `InventoryBatches` source-identity key `(SourceBranchId, SourceRecordId, SourcePurchaseReceiptLineId, ProductId, ProductUnitId)`, backed by the named unfiltered unique index `UX_InventoryBatches_SourceReceiptProvenance`. This is a Central-local FK only; no Branch database FK is introduced. The Branch source retains its own local tuple. The global 226-table field-level package review remains a separate Phase 7 gate.

## 14.31A Supplier return line batch/product/unit consistency — historical finding, closed by TD-32C §20.2 — 2026-12-03

The same TD-17 §8.1 / TD-18 §4.1 / TD-32C §16 comparison found a second unresolved integrity detail for `procurement.SupplierReturnLines`:

- The Branch line stores `InventoryBatchId`, `ProductId` and `ProductUnitId`. TD-32C §16.2 lists a Branch-local FK from `inventory.InventoryBatches` to `SupplierReturnLines.InventoryBatchId`, but does not define a composite FK that proves the referenced batch belongs to the line's ProductId/ProductUnitId.
- TD-18 defines ProductId/ProductUnitId on Branch `inventory.InventoryBatches`, but does not define the alternate key `(InventoryBatchId, ProductId, ProductUnitId)` for the supplier-return relationship. The approved receipt-provenance composite FK pattern is defined for `InventoryBatches.SourcePurchaseReceiptLineId`; it is not automatically a reverse key for supplier-return lines.
- TD-32C §16.2 does not enumerate local Product/ProductUnit FKs from Branch `SupplierReturnLines` to the Branch catalogue projections, nor the corresponding Central-local Product/ProductUnit relationships for the synchronized copy.
- The Central batch projection in TD-32L uses a generated `CentralInventoryBatchId` and preserves the Branch batch GUID in `SourceRecordId`; a Central FK therefore needs an explicit same-Branch/source-identity or Central-projection key tuple. It cannot simply reuse the Branch `InventoryBatchId` as the Central PK.

**Closure update 2026-12-13:** The exact tuple strategy is now defined in TD-32C §20.2 and aligned with TD-17 §8.1, TD-14, TD-32E and TD-32L §§3.1/20. Branch `SupplierReturnLines` uses the local composite FK `(InventoryBatchId, PurchaseReceiptLineId, ProductId, ProductUnitId)` to the Branch `InventoryBatches` alternate key; Central uses the corresponding five-column tuple including `SourceBranchId` against the Central projection. Product/ProductUnit local FKs are specified in each database. The batch separately references its local receipt-line copy, avoiding a direct duplicate receipt-line FK on SupplierReturnLines. Both copies use NO ACTION; no cross-database FK is created. The global 226-table field-level package review remains a separate Phase 7 gate.

## 14.32 Central InventoryBatch to Central PurchaseReceiptLine projection FK and one-to-zero-or-one uniqueness — reconciled — 2026-12-04

TD-32L §§3.1 and 10.5 specify a Central-local composite FK from Central `inventory.InventoryBatches` through `(SourcePurchaseReceiptLineId, ProductId, ProductUnitId)` to the Central `procurement.PurchaseReceiptLines` copy. The matching Central receipt-line alternate key `(PurchaseReceiptLineId, ProductId, ProductUnitId)` is declared in TD-32C §18.6. The Branch source retains its separate Branch-local composite FK. No cross-database FK is created.

The owner approved the exact dependent uniqueness scope: Central `inventory.InventoryBatches` has filtered unique index `UX_InventoryBatches_SourceBranch_SourcePurchaseReceiptLine` on `(SourceBranchId, SourcePurchaseReceiptLineId)` WHERE `SourcePurchaseReceiptLineId IS NOT NULL`. This enforces at most one Central batch projection per Branch/source receipt-line identity, permits the same source GUID to exist in different Branch databases, and allows any number of rows whose receipt-line provenance is NULL. It preserves the TD-17 §6.2 / TD-32C §13 one-receipt-line-to-at-most-one-batch rule without imposing a global uniqueness constraint on Branch-generated GUIDs.

The receipt-copy target key and the dependent filtered-unique index are now both specified. TD-14, TD-17, TD-32C and TD-32L are aligned. This closes the documentation-level target-key/uniqueness parity item only; SQL Server positive/negative uniqueness tests, projection idempotency and concurrency evidence remain part of the final implementation gates. No cross-database FK, EF Core mapping, DDL or migration is authorized by this reconciliation.

## 14.33 Central InventoryBatch to StockTransferLine source-reference parity — reconciled by TD-32L §§5.2/10.5 — 2026-12-03

TD-32L §§5.2 and 10.5 specify the Central projected `inventory.InventoryBatches.SourceStockTransferLineId` as an optional, non-unique Central-local composite FK to Central `inventory.StockTransferLines(StockTransferLineId, ProductId, ProductUnitId)`. TD-32L §5.2 declares the matching alternate key on Central StockTransferLines. The Branch-side `SourceStockTransferLineId` remains a GUID correlation only; no Branch FK to Central transfer tables is created.

TD-14 now records this batch-to-source-transfer-line provenance relationship as a separate Central-local relationship. It is distinct from the opposite-direction `CentralSourceInventoryBatchId` FK on Central StockTransferLines, which selects an existing source batch for a new transfer. The two relationships have different purposes and must not be conflated.

This closes the documentation-level FK-vs-correlation question for `SourceStockTransferLineId`. It does not prove deployed SQL or runtime behavior; final whole-package reconciliation and owner sign-off remain open. No implementation authorization is created.

## 14.34 TD-32L InventoryBatch alternate-key declaration aligned across sections — 2026-12-03

A targeted follow-up verified that the exact alternate key `(CentralInventoryBatchId, ProductId, ProductUnitId)` used by the Central `StockTransferLines.CentralSourceInventoryBatchId` composite FK is already explicitly declared in TD-32L §10.5. The earlier review had compared §5.2 with §3.1 only and missed the later comprehensive key-parity declaration; therefore, the key is not absent from the approved physical package.

TD-32L §3.1 has now been aligned to list all three alternate keys together: `(CentralInventoryBatchId, SourceBranchId)`, `(CentralInventoryBatchId, SourceBranchId, ProductId, ProductUnitId)`, and `(CentralInventoryBatchId, ProductId, ProductUnitId)`. TD-14 now points to the existing approved three-column key and retains the Application validation that the source batch belongs to the transfer header's SourceBranchId.

This is a cross-section documentation-parity correction only. No new alternate key, FK, schema shape or business rule is introduced; the existing TD-32L §10.5 contract remains authoritative.
## 14.35 TD-13 Product Catalog inventory table formatting corrected — 2026-12-03

Moving the existing `procurement.SupplierProductIdentifiers` row to the Suppliers/Procurement subsection in PR #204 left an empty line inside the TD-13 §3.2 Product Catalog Markdown table. That blank line prematurely terminated the table before the remaining `catalog.*` rows. The empty line has been removed so all Product Catalog candidate rows remain in one table. No inventory entry, placement, schema design, ownership or business rule changed.

Documentation formatting only; no code, EF Core mapping, DbContext, DDL, migration or runtime behavior changed. The whole-package reconciliation and final Central/Branch sign-off remain open.

## 14.36 TD-32M StockTransferReceiptLine FK boundary corrected — 2026-12-03

A cross-check of TD-14 §17 against the owner-approved TD-32M §§5.1–5.2 found that the relationship row for `StockTransferLines` → `StockTransferReceiptLines` incorrectly labeled the FK as Branch-local. TD-32M explicitly defines `StockTransferId` and `StockTransferLineId` on the Branch source receipt row as Central GUID correlations with no cross-database FK; the Central synchronized receipt projection has the local FKs to Central `StockTransfers` and `StockTransferLines`.

TD-14 has been corrected to distinguish the two database copies:
- Central `StockTransferLines` → Central `StockTransferReceiptLines` projection: Central-local FK.
- Branch `StockTransferReceiptLines` → Branch `InventoryBatches` and `InventoryMovementLines`: Branch-local FKs.
- Central `StockTransferReceiptLines` projection → Central `InventoryBatches` and `InventoryMovementLines` projections: Central-local FKs preserving same-database projection integrity.
- Branch source `StockTransferId` and `StockTransferLineId` remain GUID correlations only; no Branch FK to Central transfer tables is created.

This correction aligns TD-14 with TD-32M and does not change the approved table shapes or add any cross-database FK. It is documentation-only; final whole-package reconciliation and owner sign-off remain open.

## 14.37A Supplier return quantity, cost and settlement physical checks — historical finding, closed by TD-32C §§20.2/20.4 — 2026-12-03

A focused comparison of TD-17 §§8.1–8.3, TD-32C §§7, 14 and 16, TD-26 §7 and TD-36 found that the Supplier Return model describes several row-local and aggregate invariants without a complete physical enforcement contract:

- TD-17 §8.1 describes `SupplierReturnLines.ReturnQuantity` as positive and `UnitCostSnapshot` as the original batch cost. TD-26 §7 requires positive-quantity and non-negative-cost CHECK constraints where the invariant is row-local, but TD-32C's named CHECK inventory and TD-36 source index currently list only the return-reason code/detail constraints for SupplierReturnLines. The exact named predicates for `ReturnQuantity > 0` and `UnitCostSnapshot >= 0` are not specified.
- TD-17 §8.3 says `SupplierReturnSettlements.SettlementAmount` is required when the compensation method has a monetary amount. The package does not define exactly which `SupplierReturnCompensationMethod` values require an amount, nor a named non-negative amount CHECK and its NULL/required predicate.
- TD-32C §7 says return quantity cannot exceed the returnable quantity after prior returns, sales/stock issues and other dispositions. This is an aggregate/concurrent invariant, not a row-local CHECK. TD-26 §7 requires such caps to be enforced transactionally, but the Supplier Return package does not yet identify the exact Branch transaction/locking boundary that prevents concurrent returns or stock issues from consuming the same available quantity.
- `SupplierReturnLines.PurchaseReceiptLineId` and `InventoryBatchId` both identify source receiving/batch provenance, but the current FK matrix treats the receipt-line GUID as a correlation unless separately approved and does not specify a composite integrity tuple proving that the selected batch originated from that exact receipt line. This must be reconciled with the already-open batch/product/unit and Central projection questions in §§14.30A–14.31A.

**Closure update 2026-12-13:** The physical-design items in this historical finding were resolved by TD-32C §§20.2/20.4 and TD-32L §§3.1/20: named positive-quantity and non-negative-cost CHECKs are specified; the compensation-method-to-amount predicate is explicit; and the source receipt/batch/product/unit tuple is enforced by the Branch and Central local composite FKs. The cumulative returnable-quantity cap remains a Branch Application transaction/concurrency gate (serialize against prior returns and stock issues); it is deliberately not represented as a row-local CHECK or cross-database FK. This closes the physical schema design portion, not the later runtime implementation/evidence gate.

## 14.38A Procurement physical table-shape coverage audit corrected — historical audit snapshot — 2026-12-03

A renewed source-level comparison of the complete TD-13 §3.3 Procurement inventory and every column-level table definition in TD-32C found that the previous closure statements in §§14.15–14.16 were too broad. Those passes correctly added eight missing mappings (four in §14.15 and four in §14.16), but they did **not** complete the physical table-shape mapping for the entire Procurement inventory. A table's presence in TD-13, TD-14, a code/CHECK registry, an FK delete-behavior matrix, or a business-rule section is not proof that its full physical column/key/index definition exists.

The following 17 Procurement table shapes still have no complete column-level physical mapping identified in TD-32C:

1. `procurement.Suppliers`
2. `procurement.SupplierReturnTerms`
3. `procurement.PurchaseRequests`
4. `procurement.PurchaseRequestDecisions`
5. `procurement.PurchaseRequestDecisionLines`
6. `procurement.PurchaseOrders`
7. `procurement.PurchaseReceipts`
8. `procurement.PurchaseReceiptLines`
9. `procurement.PurchaseReceiptDecisions`
10. `procurement.PurchaseReceiptDecisionLines`
11. `procurement.SupplierInvoices`
12. `procurement.SupplierInvoiceMatchLines`
13. `procurement.SupplierInvoiceDiscrepancies`
14. `procurement.SupplierReturns`
15. `procurement.SupplierReturnLines`
16. `procurement.SupplierReturnEvents`
17. `procurement.SupplierReturnSettlements`

Some of these tables already have logical column definitions in TD-17, business/transaction rules in TD-32C §§2–7, numeric CHECK entries in TD-34/TD-36, or FK/delete references in TD-32C §16. Those partial references do not provide the complete physical mapping required for implementation. In particular, the existence of `SupplierInvoiceMatchLines` and `SupplierInvoiceDiscrepancies` in the inventory and numeric-code registry does not supply their physical columns, composite keys, match indexes, or transactional aggregate-cap enforcement. Likewise, the receipt and supplier-return tables need explicit Central/Branch physical copies and projection/source-identity rules where applicable.

The prior statement in §14.16 that Procurement table-shape coverage was complete against TD-17 is superseded by this finding. The prior §14.15/§14.16 additions remain valid for the eight tables they actually mapped; they are not rolled back.

Next reconciliation work must create a per-table physical parity matrix against TD-17, TD-14, TD-12 and TD-31, then close the missing column-level mappings and exact Central/Branch projection boundaries. For every table, verify columns/types/nullability, PKs, local FKs and exact alternate-key tuples, unique/filtered indexes, CHECK predicates, decimal precision, rowversion, delete actions, source identity, transaction/locking boundaries and idempotency. Do not invent schema fields, keys or constraints while closing this gap.

This is an audit-status correction only. It does not add or approve any table shape, business rule, FK, alternate key, index, CHECK, DDL, EF Core mapping, DbContext or migration. The whole-package audit and explicit final owner sign-off of both Central and Branch physical packages remain mandatory before implementation.

## 14.39A Procurement 17-table physical mapping gap matrix — historical audit snapshot — 2026-12-03

Following the correction in §14.38A, this matrix separates existing logical/business evidence from the missing column-level physical table definitions in TD-32C. A code CHECK row, FK/delete-behavior row, business workflow, or related child-table mapping does not count as a complete table shape. The eight table mappings added in TD-32C §§15.1–15.4 and §§15.6–15.9 remain valid; SupplierPayments, SupplierPaymentAllocations and PurchaseOrderRevisions also retain their existing mappings in §§6.1, 6.2 and 10.3 respectively.

| Table | TD-17 source | Authority / copies | Existing TD-32C evidence | Missing physical mapping work |
|---|---|---|---|---|
| `procurement.Suppliers` | §3.1 | Central | TD-32C §17 physical mapping; §14 status CHECK; §16 FK/delete references | **Closed in TD-32C §17:** full columns, PK/alternate keys, supplier-code uniqueness, actor relationships, rowversion and row-local constraints |
| `procurement.SupplierReturnTerms` | §3.4 | Central | TD-32C §17 physical mapping; §14 compensation/transport code CHECKs; §16 supplier FK reference | **Closed in TD-32C §17:** full columns, supplier/version uniqueness, effective-period keys/indexes, immutability and nullable-term predicates |
| `procurement.PurchaseRequests` | §4.1 | Branch request origin; Central workflow copy | §3.1; §18.1 physical mapping; §14 status CHECK | **Closed in §18.1:** Branch/Central shapes, source identity, local Branch FK boundary, status/index/rowversion and durable synchronization idempotency |
| `procurement.PurchaseRequestDecisions` | §4.2 | Central | §18.2 physical mapping; §14 decision CHECK | **Closed in §18.2:** full header, append-only decision identity, actor/time/rowversion, local FK, alternate key and indexes; replay protection uses TD-12 |
| `procurement.PurchaseRequestDecisionLines` | §4.2 | Central | §18.3 physical mapping; §14 line-decision CHECK | **Closed in §18.3:** helper PurchaseRequestId, same-request composite FKs, unique line-per-decision, quantity predicate and rowversion |
| `procurement.PurchaseOrders` | §5.1 | Central | §18.4; §10.3 revisions; §14 status CHECK | **Closed in §18.4:** full header, supplier/request FKs, current-revision composite pointer, approval actor pairing, rowversion and indexes |
| `procurement.PurchaseReceipts` | §6.1 | Branch execution; Central synchronized projection | §18.5; §4 exception workflow; §14 receipt-status CHECK | **Closed in §18.5:** Branch/Central shapes, source identity, local/correlation FK split, Draft exception gate, status/rowversion and indexes |
| `procurement.PurchaseReceiptLines` | §6.2 | Branch execution; Central synchronized projection | §18.6; §13 provenance; §14.32 | **Table mapping closed in §18.6:** copy shapes, Central receipt-copy alternate keys, quantity/cost CHECKs and product/unit FKs. Central InventoryBatches dependent filtered-unique index is now documented and reconciled in §14.32 |
| `procurement.PurchaseReceiptDecisions` | §6.3 | Central | §18.7; §14 decision/type CHECKs | **Closed in §18.7:** full append-only header, receipt FK, alternate key, actor/time/rowversion and indexes; replay protection uses TD-12 |
| `procurement.PurchaseReceiptDecisionLines` | §6.3 | Central | §18.8; §14 decision CHECK | **Closed in §18.8:** helper PurchaseReceiptId, same-receipt composite FKs, unique line-per-decision and approved-excess predicates |
| `procurement.SupplierInvoices` | §7.1 | Branch registration; Central match review/approval copy | TD-32C §19.1; §14 invoice-status CHECK; §16 FK references | **Closed in TD-32C §19.1:** Branch/Central copy columns, source identity, normalized supplier-invoice key, amount/status predicates and indexes |
| `procurement.SupplierInvoiceMatchLines` | §7.2 | Central | TD-32C §19.2; §14 match-status CHECK; §16 FK references | **Closed in TD-32C §19.2:** full columns, same-parent local FK tuples to invoice/PO/receipt lines, deterministic match identity, aggregate quantity caps and indexes |
| `procurement.SupplierInvoiceDiscrepancies` | §7.3 | Central | TD-32C §19.3; §14 discrepancy/resolution CHECKs; §16 FK references | **Closed in TD-32C §19.3:** full columns, resolution actor/time consistency, line/header FK policy, uniqueness and query indexes |
| `procurement.SupplierReturns` | §8.1 | Branch request origin; Central approval/synchronized copy | TD-32C §20.1; §14 return-status CHECK; §16 FK references | **Closed in TD-32C §20.1:** Branch/Central header shapes, source identity, approval actor/timestamp predicates, lifecycle and query indexes |
| `procurement.SupplierReturnLines` | §8.1 | Branch origin; Central synchronized copy | TD-32C §20.2; §14 reason/detail CHECKs; §16 batch FK row; TD-24 §§14.29, 14.30A–14.32 and 14.37A | **Closed in TD-32C §20.2:** full copy shapes, batch/product/unit/receipt identity tuple, Central projection target/index support, positive quantity/non-negative cost CHECKs and returnable-quantity transaction boundary |
| `procurement.SupplierReturnEvents` | §8.2 | Branch facts; Central synchronized history | TD-32C §20.3; §14 event-type CHECK; §16 FK reference | **Closed in TD-32C §20.3:** full event columns, source identity and replay/idempotency strategy, actor/time and projection indexes |
| `procurement.SupplierReturnSettlements` | §8.3 | Central | TD-32C §20.4; §14 compensation/status CHECKs; §16 FK reference; TD-24 §14.37A | **Closed in TD-32C §20.4:** full settlement columns, compensation-method-to-amount rule, non-negative amount CHECK, supplier-reference uniqueness and actor/status timestamp predicates |

### Procurement mapping sequence — completed

1. **Supplier master and terms:** Suppliers; SupplierReturnTerms.
2. **Purchase request, order and receiving:** PurchaseRequests; PurchaseRequestDecisions; PurchaseRequestDecisionLines; PurchaseOrders; PurchaseReceipts; PurchaseReceiptLines; PurchaseReceiptDecisions; PurchaseReceiptDecisionLines.
3. **Supplier invoice and three-way match:** SupplierInvoices; SupplierInvoiceMatchLines; SupplierInvoiceDiscrepancies.
4. **Supplier returns and compensation:** SupplierReturns; SupplierReturnLines; SupplierReturnEvents; SupplierReturnSettlements.

This matrix is an audit/navigation aid, not an approval of the whole Central/Branch package. All four Procurement mapping batches are now documented and owner-approved: supplier master/terms in TD-32C §17, purchase requests/orders/receiving in §18, invoice matching in §19, and supplier returns/compensation in §20. The global 226-table row-by-row audit and final Central/Branch package sign-off remain open. No EF Core mapping, DbContext, DDL, migration or implementation authorization is created by this matrix.

**2026-12-04 status update:** Procurement mapping batch 1 (Central `procurement.Suppliers` and `procurement.SupplierReturnTerms`) has been owner-approved and physically documented in TD-32C §17. Batch 2 (purchase requests, decisions, orders and receiving) is documented in TD-32C §18; its owner approval and cross-document parity are recorded in §14.40. Batches 3 and 4 are now documented and owner-approved in §§14.41–14.42. This does not imply final approval of the whole Central/Branch physical package or authorize EF Core, DbContext, DDL or migrations.



## 14.40 Procurement batch 2 physical mapping and source reconciliation — 2026-12-04

Procurement mapping batch 2 is documented in TD-32C §18 and approved for this physical-mapping slice. The eight table shapes are `PurchaseRequests`, `PurchaseRequestDecisions`, `PurchaseRequestDecisionLines`, `PurchaseOrders`, `PurchaseReceipts`, `PurchaseReceiptLines`, `PurchaseReceiptDecisions` and `PurchaseReceiptDecisionLines`. Existing `PurchaseRequestLines` (§15.3) and `PurchaseOrderLines` (§15.8) are reused rather than duplicated.

The mapping was reconciled against TD-17 §§4.1–6.3, TD-14's same-database/cross-database relationship rules, TD-12's durable Inbox/Outbox/ProcessedOperations/BranchCommands contract, TD-31's transaction/idempotency rules and TD-32C §§3–4. The reconciliation records:

- Branch authority and stable GUID preservation for request/receipt copies; Central owns request/receipt decisions and PO authority.
- Composite helper-key FKs on decision lines so each decision header and referenced line must belong to the same request/receipt.
- Central PO revision pointer integrity through the existing PurchaseOrderRevisions composite alternate key.
- Exceptional receipt intent is persisted as a Draft before Central approval; no submission or physical acceptance is allowed until the approval command is applied. This refines TD-17 §6.1 wording and is aligned with TD-32C §3–4.
- Exact excess approval is recorded per receipt line; Branch alone posts accepted quantity, InventoryBatch and InventoryMovement, atomically with ProcessedOperations under the stable command OperationId. Central never writes Branch stock.
- All local FKs use NO ACTION; Branch-side Central identifiers remain correlations, never cross-database FKs.
- The Central receipt projection alternate key required by the Central InventoryBatch FK is declared; the owner-approved dependent Central filtered-unique index `UX_InventoryBatches_SourceBranch_SourcePurchaseReceiptLine` is documented in TD-32L §§3.1/10.5 and reconciled as closed under §14.32.

The physical source columns, keys, constraints and index additions are documented. The CHECK source index and manifest are updated for the newly named row-local predicates. This is documentation-level reconciliation only; it does not verify generated SQL, deployed constraints, or SQL Server concurrency behavior.

At the time this batch-2 note was first recorded, invoice matching and supplier returns remained. They were subsequently documented and owner-approved in TD-32C §§19–20, as recorded in TD-24 §§14.41–14.42. No Procurement table-mapping batch remains open; the global 226-table Central/Branch audit and final package sign-off remain separate gates.

The global 226-table row-by-row audit, final Central/Branch projection parity, explicit whole-package owner sign-off and SQL Server 2025 integration evidence remain separate gates. No EF Core entity/configuration, DbContext, DDL or migration is authorized.


## 14.41 Procurement batch 3 — supplier invoice and strict three-way match — 2026-12-04

Owner approval: strict three-way matching is mandatory. An invoice line is eligible for approval only when matched to an approved PurchaseOrderLine and an actual PurchaseReceiptLine. A PurchaseReceiptLine with NULL PurchaseOrderLineId (exceptional receiving) is ineligible, even if its exceptional receipt was centrally approved. Such invoice content is recorded as a discrepancy and cannot be used to authorize payment or be reclassified as a three-way match.

TD-32C §19 maps the three batch-3 tables:
- SupplierInvoices — Branch registration origin with stable Central approval projection; normalized supplier invoice duplicate key, status/approval consistency and immutable source identity.
- SupplierInvoiceMatchLines — Central; same-parent composite FKs to invoice line, approved PO line and actual receipt line; positive matched quantity; unique match tuple; aggregate quantity caps enforced transactionally.
- SupplierInvoiceDiscrepancies — Central; header/optional line discrepancy, controlled type/status values, resolution actor/time/reason consistency and open-discrepancy index.

Reconciliation boundaries: no cross-database FKs; all Central FKs use NO ACTION; invoice/PO/receipt currency must agree; no unapproved price/quantity tolerance is assumed; one invoice line may split across multiple receipt lines; aggregate matched quantity cannot exceed invoice, receipt or remaining PO quantities. Central serializes aggregate validation and approval under row-version concurrency. Approval and payment remain blocked while any invoice line lacks valid PO/receipt coverage or an unresolved discrepancy remains.

This is a documentation-level physical mapping. TD-36/TD-37 CHECK source-index and manifest parity was refreshed for the named row-local constraints. SQL Server enforcement, concurrency behavior and integration tests remain implementation evidence gates. Procurement batch 4 (supplier returns and compensation) is documented in §14.42; the Central receipt-provenance filtered-unique index is reconciled in §14.32. The final 226-table Central/Branch audit remains open. No EF Core, DbContext, DDL or migration is authorized.


## 14.42 Procurement batch 4 — supplier returns and compensation — 2026-12-04

Owner approval: the four Batch 4 recommendations are accepted. TD-32C §20 now maps all four Procurement tables in the supplier-return group: SupplierReturns, SupplierReturnLines, SupplierReturnEvents and SupplierReturnSettlements.

The physical reconciliation records:
- Stable Branch source GUIDs are preserved in Central synchronized copies; Branch owns physical stock and return handover, while Central owns supplier approval and compensation settlement.
- Branch and Central enforce exact return-line provenance using composite tuples that bind InventoryBatchId, PurchaseReceiptLineId, ProductId and ProductUnitId to the same source batch. The Central tuple includes SourceBranchId and points only to the Central InventoryBatches projection.
- Return quantity is calculated in inventory base units from ledger-backed batch/location balances, excluding reserved, quarantined and other unavailable quantities, then subtracting active supplier-return request reservations. Prior sales, transfers, disposal and completed supplier-return handovers are already reflected in OnHand and are not deducted twice.
- Active return reservations cover Requested, UnderReview, Approved and Prepared. All stock-issue/reservation paths serialize against the same batch lock and include these reservations. Handover movement plus HandedOver status, and reservation release plus rejection/cancellation, are atomic Branch transactions.
- SettlementAmount is positive and required for Refund/CreditNote, NULL for Replacement, and optional-positive for AgreedPerCase. Confirmed settlement requires non-empty SupplierReference, SettledAtUtc and ConfirmedByUserId.
- Named CHECK source-index/manifest parity is updated for all new row-local constraints. All local FKs use NO ACTION; no cross-database FK is introduced.

This closes the Procurement batch-4 documentation mapping only. The dependent Central InventoryBatches filtered-unique index is now reconciled in §14.32. The global 226-table Central/Branch physical audit, final package approval and SQL Server 2025 concurrency/integration evidence remain open. No EF Core mapping, DbContext, DDL or migration is authorized.

## 14.43 Procurement gap-ledger closure and unresolved-status reconciliation — 2026-12-04

The historical findings in §§14.30A–14.31A and §14.37A are resolved by the owner-approved physical mappings in TD-32C §§19–20 and the reconciliations in §§14.41–14.42:

- **§14.30A / §14.31A — supplier-return source lineage:** TD-32C §20.2 now defines Branch and Central composite alternate-key/FK tuples binding the return line to its exact source batch, receipt line, product and inventory unit. The Central tuple is scoped by SourceBranchId and references only the Central batch projection. This closes the previously missing source-lineage and projection-boundary mapping; it does not create a cross-database FK.
- **§14.37A — row-local and aggregate supplier-return enforcement:** TD-32C §§20.2 and 20.4 name the positive ReturnQuantity and non-negative UnitCostSnapshot CHECKs, define compensation-method amount/nullability predicates, and require supplier reference, confirmation time and confirmer identity for Confirmed settlement. Section 20.5 defines the ledger-backed available-quantity calculation, active-return reservation states, shared batch-lock serialization across stock issue/reservation paths, and atomic handover/rejection transitions. This closes the physical documentation gap, not SQL Server runtime/concurrency evidence.
- **§14.38A / §14.39A — Procurement physical table-shape inventory:** The 17 previously listed table shapes are now mapped across TD-32C §§17–20: supplier master/terms (§17), requests/orders/receiving (§18), supplier invoices/matching/discrepancies (§19), and supplier returns/events/settlements (§20). The per-table mappings define the applicable Branch source/Central authority or projection boundaries. The earlier 17-table gap list is retained as historical audit evidence, not as a current open mapping list.

No Procurement table-shape mapping remains open. This is limited to Procurement documentation closure and does not certify the global 228-table audit, final Central/Branch package approval, generated SQL, deployed constraints, or SQL Server 2025 concurrency/integration evidence. No EF Core mapping, DbContext, DDL, migration or persistence implementation is authorized by this reconciliation.


## 14.16 Numeric registry crosswalk count correction — 2026-12-05

A fresh source-level recount of TD-37 through TD-40 was performed against the current default-branch CSV files and reconciled with TD-34 §§19.5–19.8. This section supersedes the historical 179-family / 208-comparison counts retained in §§14.13–14.14 and earlier checkpoints.

| Artifact | Verified data rows | Additional verified result |
|---|---:|---|
| TD-37 physical CHECK source manifest | 285 | 261 distinct constraint names; 12 source documents represented |
| TD-38 code-family physical mapping | 212 | 183 distinct physical CodeFamily labels; Central/Branch copies remain separate rows |
| TD-39 registry-family coverage | 182 | 182 distinct TD-34 family labels; all have a physical mapping after 11 explicit label aliases |
| TD-40 numeric predicate parity | 207 | 207/207 rows report Match; no numeric-set mismatch |

The counts above were recomputed from the CSV contents, not copied from an earlier summary. TD-34 §§19.5–19.8 remains the semantic authority for the 182 registry labels and the 207-row predicate comparison. The 183 distinct CodeFamily strings in TD-38 are physical mapping labels and must not be confused with the 182 canonical TD-34 family labels; aliases account for the difference.

**Scope limitation:** this correction validates document row counts, family coverage and numeric set comparison only. It does not verify that SQL CHECK constraints exist, are enabled/trusted, or behave correctly in SQL Server. It does not complete the 226-table column/FK/index/precision/rowversion/delete/projection/transaction audit, the final Central and Branch package sign-off, or the separate security and runtime evidence gates. EF Core mappings, DbContexts, DDL and migrations remain blocked.


## 14.17 Central Identity and Branch Access physical audit — 2026-12-05

TD-41 records the first bounded batch of the final 226-table audit: the 20 Identity/Organization inventory entries in TD-13 §3.1. All 20 entries have an identifiable physical-definition source across TD-15, TD-32A and TD-32D; this is source crosswalk coverage, not complete field-level or SQL Server verification.

The batch identified three open items before whole-package sign-off:

1. **TD-32D BranchEmployeeSessions integrity:** the physical contract does not state whether EmployeeId and DeviceId must be protected by same-snapshot composite FKs to BranchAccessSnapshotEmployees and BranchAccessSnapshotDevices, or by an explicitly documented transaction-only enforcement boundary. TD-14 also omits these session dependencies.
2. **Branch snapshot bootstrap:** TD-32D's filtered unique index guarantees at most one active snapshot, not existence of one. The initial no-snapshot provisioning state and the post-activation exactly-one invariant need explicit lifecycle wording.
3. **Relationship traceability:** TD-14 must reflect the final enforcement decision for BranchEmployeeSessions and its snapshot employee/device dependencies.

See [TD-41 — Central Identity and Branch Access Physical Audit](41-central-identity-branch-access-physical-audit.md) for the table crosswalk, source references, findings and evidence boundaries.

No FK, column, index, CHECK, or lifecycle behavior was changed by this audit. The findings remain open pending an explicit design decision and cross-document reconciliation. SQL Server 2025 evidence, the remaining 206 inventory entries, whole-package Central/Branch sign-off, and security/legal evidence remain outstanding. EF Core, DbContexts, DDL and migrations remain blocked.


## 14.18 Product Catalog Central/Branch physical audit — 2026-12-05

TD-42 records the second bounded batch of the final 226-table audit: all 15 Product Catalog entries in TD-13 §3.2 have detailed table specifications in TD-16, with physical refinements in TD-32B and bilingual projection rules in TD-32K. This is source crosswalk coverage, not final field-level approval or SQL Server execution evidence.

The batch identified three open items:

1. **Actor references:** TD-16 identifies nine Central actor columns across ProductCategories, Products, ProductBranchAvailability, ProductBarcodes, ProductMedia and ProductRequestDecisions, but TD-14 §3 and TD-32B §14 do not explicitly define their Central auth.Users FK and Branch correlation/projection treatment.
2. **Unnamed row-local CHECKs:** several Product Catalog invariants and optional localized-pair checks have predicates but no stable constraint names. Reconcile them with TD-26 naming rules and add the named predicates to TD-36/TD-37.
3. **Structured request payload:** TD-16 ProductRequestLines.ProposedAdditionalInfo is described as structured data without an explicit encoding, schema version, size limit or strict validation contract. Clarify whether it is JSON and apply TD-26 §5 if so.

See [TD-42 — Product Catalog Central/Branch Physical Audit](42-product-catalog-central-branch-physical-audit.md) for the 15-table crosswalk, confirmed design reconciliations, exact source references and evidence gates.

No physical schema shape was changed by this audit. The 15/15 result does not close the remaining 191 inventory entries, SQL Server 2025 verification, security/object-storage evidence or explicit whole-package Central/Branch sign-off. EF Core, DbContexts, DDL and migrations remain blocked.


## 14.19 Suppliers and Procurement Central/Branch physical audit — 2026-12-05

TD-43 records the third bounded batch of the final 226-table audit: all 28 Procurement inventory entries have identifiable logical/physical sources across TD-17 and TD-32C. The batch reconciles the Central supplier/PO/payment authority, Branch-originated requests/receipts/invoices/returns, stable source GUIDs, composite integrity and NO ACTION local-FK policy. This is source coverage, not SQL Server execution evidence.

Three findings were open at the initial TD-44 review baseline; their later dispositions are recorded in the TD-44 audit and TD-52:

1. **Supplier return receipt identity:** TD-17 identifies PurchaseReceiptId as the original receiving GUID, but TD-32C §20.1 describes the Branch value as a Central GUID correlation even though PurchaseReceipts are Branch-origin execution records with Central copies. Decide whether a Branch-local NO ACTION FK is required or explicitly document the transaction-only integrity contract and correct source-identity wording.
2. **Payload schema versioning:** TermsPayload, AcceptedReasons, PurchaseOrderRevisions.SnapshotPayload and PurchaseRequestLines.ProposedAdditionalInfo need explicit serialization/schema-version/size/validation contracts consistent with TD-26 §5.
3. **Unnamed row-local checks:** SupplierPayments.PaymentAmount, SupplierPaymentAllocations.AllocatedAmount and PurchaseOrderRevisions revision/payload predicates need stable constraint names and inclusion in TD-36/TD-37.

See [TD-43 — Procurement Central/Branch Physical Audit](43-procurement-central-branch-physical-audit.md) for the 28-table crosswalk, confirmed boundaries, exact findings and remaining evidence gates.

No schema shape was changed by this audit. The remaining 163 inventory entries, SQL Server 2025 verification, whole-package Central/Branch sign-off and runtime/security evidence remain open. EF Core, DbContexts, DDL and migrations remain blocked.


## 14.20 Inventory and Stock Central/Branch physical audit — 2026-12-05

TD-44 records the fourth bounded batch of the final 226-table audit: all 36 Inventory/Stock entries in TD-13 §3.4 have identifiable logical/physical sources across TD-18, TD-32E, TD-32L and TD-32M. The review reconciles Branch stock authority, Central governance/projections, batch provenance, reservations, stocktake, partial transfers, quarantine and disposal. This is source coverage, not SQL Server execution evidence.

Three findings remain open:

1. **Branch catalogue FK parity — subsequently reconciled:** The initial review noted that TD-18 left Product/ProductUnit FKs conditional. TD-32E Appendix A now enumerates the required per-table Branch-local Product/ProductUnit FK tuples and NO ACTION behavior; F-44-01 evidence is recorded in TD-52 and PRs #302/#304.
2. **Same-batch tuple integrity:** Branch InventoryBalances and InventoryMovementLines carry InventoryBatchId, ProductId and ProductUnitId, but the Branch FK matrix lists only the single-column batch FK. Decide and document an InventoryBatches alternate key (InventoryBatchId, ProductId, ProductUnitId) and dependent composite FKs so stock rows cannot pair a batch with another product/unit.
3. **Unnamed row-local stock checks:** batch quantity/cost, balance bucket, movement quantity, reservation conversion/allocation, stocktake snapshot, quarantine, disposal and stock-increase predicates need stable CHECK names and inclusion in TD-36/TD-37. Aggregate/concurrency invariants remain transactional.

See [TD-44 — Inventory and Stock Central/Branch Physical Audit](44-inventory-stock-central-branch-physical-audit.md) for the 36-table crosswalk, exact findings and evidence gates.

No physical schema shape was changed by this audit. The remaining 127 inventory entries, SQL Server 2025 verification, whole-package Central/Branch sign-off and runtime/security/retention evidence remain open. EF Core, DbContexts, DDL and migrations remain blocked.


## 14.21 Pricing, Promotions and Coupons Central/Branch physical audit — 2026-12-05

TD-45 records the fifth bounded batch of the final 226-table audit: all 12 Pricing/Promotions entries in TD-13 §3.5 have identifiable logical/physical sources across TD-19 and TD-32F. The batch reconciles Central publication authority, atomic Branch snapshots, deterministic promotion rules, offline quota issuance/consumption and redemption idempotency. This is source coverage, not SQL Server execution evidence.

Five findings remain open:

1. **Branch-local FK matrix:** enumerate exact local NO ACTION relationships for ProductPrices, PromotionVersions, Promotions, PromotionConditions, PromotionRewards, Coupons, redemptions and any local quota parents where the referenced projection is persisted. Keep version-number snapshots as Central correlations and prohibit cross-database FKs.
2. **Active snapshot lifecycle:** the filtered unique index on BranchPricingSnapshots guarantees at most one active row, not existence. Define the initial provisioning state and block price-dependent operations until the first complete publication is atomically activated; thereafter require exactly one active row.
3. **Typed redemption references:** TransactionType distinguishes POSInvoice from OnlineOrder, but the exact transaction/customer key mapping and local-FK/correlation policy remain open. Reconcile TD-14 and TD-32F §13 without creating a polymorphic FK.
4. **Unnamed row-local checks:** version/date, price, promotion limits, condition thresholds, reward/redemption values and quota-bound predicates need stable names and inclusion in TD-36/TD-37.
5. **Actor references:** TD-19 defines Central CreatedByUserId/ApprovedByUserId columns across pricing tables, but TD-14 §6 and TD-32F §13.1 do not enumerate their Central auth.Users FK or Branch source-correlation treatment.

See [TD-45 — Pricing, Promotions and Coupons Central/Branch Physical Audit](45-pricing-promotions-central-branch-physical-audit.md) for the 12-table crosswalk, exact findings and remaining evidence gates.

No physical schema shape was changed by this audit. The remaining 115 inventory entries, SQL Server 2025 verification, whole-package Central/Branch sign-off and runtime/security evidence remain open. EF Core, DbContexts, DDL and migrations remain blocked.


## 14.22 POS, Sales, Returns and Cash Drawers Central/Branch physical audit — 2026-12-05

TD-46 reconciles the POS/Sales module across TD-13, TD-14, TD-20 and TD-32G. The source documents define 24 distinct physical tables. TD-13 §3.6 previously listed only 23: the owner-approved `sales.SalesInvoiceDiscountLineAllocations` table in TD-20 §5.5.1 / TD-32G §17 was missing. This branch adds the table to TD-13 and adds its two parent relationships to TD-14 §7.

The current TD-13 inventory contains 227 unique entries. Further later-approved physical additions must still be reconciled; do not silently treat the current inventory count as proof that no additional physical table exists.

Six findings remain open:

1. **Return disposition inventory FKs:** SalesReturnDispositions.InventoryMovementId and InventoryQuarantineId are Branch-local references to Inventory tables but are absent from the TD-32G §18.1 FK matrix. InventoryDisposalRequestId is described as a Central GUID even though TD-18 defines Branch-originated InventoryDisposalRequests; clarify its source identity and local FK/correlation treatment.
2. **Central POS projection FK tuples:** TD-32G §18.2 explicitly leaves Central projection tuple parity open. Enumerate the exact same-Branch parent/child composite keys for invoice, discount allocation, batch issue, return and inspection/disposition projections.
3. **Unnamed row-local checks:** invoice-line amounts/quantities, typed attribute snapshot, basket-discount allocation and return inspection/disposition predicates need stable CHECK names and inclusion in TD-36/TD-37.
4. **Return calculation acceptance:** return valuation must consume the immutable SalesInvoiceDiscountLineAllocations from the original invoice; it must never recompute historical basket discounts from current promotion/price/catalogue data.
5. **Sale/return batch provenance:** SalesInvoiceBatchIssues, CompositeSaleComponentIssues and SalesReturnBatchAllocations need complete same-product/unit and original-invoice-line tuple integrity.
6. **Tender allocation references:** SalePaymentAllocations.PaymentTransactionId and PaymentMethodId need an explicit Branch-local FK/correlation matrix and NO ACTION policy.

See [TD-46 — POS, Sales, Returns and Cash Drawers Central/Branch Physical Audit](46-pos-sales-central-branch-physical-audit.md) for the 24-table crosswalk, the two inventory/relationship corrections, exact findings and evidence gates.

No physical schema shape was changed by this audit. The current inventory contains 227 unique entries; source crosswalks completed to date cover 135/227, leaving 92 inventory entries for the remaining batches. Further later-approved physical additions must still be reconciled. SQL Server 2025 verification, whole-package Central/Branch sign-off and runtime/security/retention evidence remain open. EF Core, DbContexts, DDL and migrations remain blocked.


## 14.23 Payments and Refunds Central/Branch physical audit — 2026-12-05

TD-47 records the seventh bounded batch of the Central/Branch physical audit: all 15 Payments/Refunds candidate entries in TD-13 §3.7 have logical/physical source locations across TD-21 and TD-32H. Fourteen are first-release physical scope; RefundAttempts remains an excluded proposal and must not become an initial-release table or migration.

Seven findings remain open:

1. **PaymentMethod local FK matrix:** PaymentMethods is persisted in Central and as an approved Branch projection, but PaymentTransactions, SalePaymentAllocations, Refunds and refund-method exception method references do not have a complete exact local NO ACTION FK matrix.
2. **Typed payment/refund source IDs:** PaymentTransactions, Refunds and RefundLines use SourceType with polymorphic source IDs. Define the exact source table/key and local-FK or transaction-only validation contract for each type and channel.
3. **Reconciliation transaction reference:** PaymentReconciliationLines.PaymentTransactionId is a Central transaction/projection GUID without an FK. Decide whether non-NULL matched rows require a Central-local FK while unmatched rows remain NULL.
4. **Split-tender refund representation:** TD-21/TD-32H require proportional refund allocation and per-tender caps, but Refunds has one OriginalPaymentTransactionId and no explicit tender-allocation row model or one-refund-per-tender rule.
5. **Actor identities:** Central payment/refund user actors need explicit auth.Users FK treatment; Branch employee actor IDs require session-snapshot validation/correlation, and Refunds.RequestedByUserId needs channel-specific semantics.
6. **Unnamed row-local checks:** payment/refund amounts, attempt numbering, provider configuration effective periods and reconciliation amount predicates need stable CHECK names and TD-36/TD-37 coverage.
7. **Structured payload contracts:** SupportedCurrencies, PublicConfiguration, SanitizedPayload and SanitizedImportMetadata need explicit format/schema-version/size/validation/redaction contracts under TD-26 §2.

TD-14 §20 records the payment-method, original-payment/refund, refund-exception, reconciliation-line and refund-line logical relationships. RefundAttempts remains an explicitly excluded proposal, not an open schema finding.

See [TD-47 — Payments and Refunds Central/Branch Physical Audit](47-payments-refunds-central-branch-physical-audit.md) for the 15-entry crosswalk, 14-table first-release scope, exact findings and evidence gates.

No physical schema shape was changed by this audit. At completion of this Payments batch, 150/227 source entries were crosswalked and 77 remained. Subsequent batches recorded in TD-24 §§14.24–14.27 completed the remaining source crosswalks; the current source coverage is 227/227. Seven Payments findings remain open: three additional design gaps were identified in the post-merge review, while RefundAttempts is confirmed as an excluded first-release proposal rather than an open schema finding. SQL Server 2025 verification, whole-package Central/Branch sign-off and provider security evidence remain open. EF Core, DbContexts, DDL and migrations remain blocked.


## 14.24 Online Orders and Fulfillment Central/Branch physical audit — 2026-12-05

TD-48 records the eighth bounded batch of the Central/Branch physical audit: all 36 Online/Fulfillment entries in TD-13 §§3.8–3.9 have identifiable logical/physical sources across TD-22 and TD-32I. The review reconciles Central order authority, Branch stock reservation/picking/delivery/pickup execution, failed-delivery returns, notification history and pickup retention. This is source coverage, not SQL Server execution evidence.

Five findings remain open:

1. **Failed-delivery inventory references:** DeliveryReturnInspections.InventoryMovementId and InventoryQuarantineId are explicitly unresolved in TD-32I §8.5. Define exact Branch-local NO ACTION FKs/composite keys to the inventory facts, with no cross-database FK.
2. **Composite tuple integrity:** separate FKs do not prove that an area belongs to its city, a fulfillment task belongs to the order's assigned Branch, or a notification/dispute customer is the order customer. OrderCancellationDecisionLines must also reference a line from the same order. Define composite alternate keys/FKs or document atomic Application enforcement.
3. **Fulfillment task cardinality:** UNIQUE(OrderId, TaskType) ensures at most one task of each type, not exactly one Picking plus one terminal Delivery/Pickup task. Document the atomic creation invariant and tests.
4. **Unnamed row-local checks:** cart quantity/unit precision, delivery fee/effective period, free-delivery rule, store policy, notification attempt, picking, failed-return, inspection and pickup-retention predicates need stable CHECK names and TD-36/TD-37 coverage.
5. **FreeDeliveryRules payload:** ConditionPayload needs an explicit encoding/schema-version/size/validation contract; if JSON, define ISJSON and versioned Application validation.

See [TD-48 — Online Orders and Fulfillment Central/Branch Physical Audit](48-online-fulfillment-central-branch-physical-audit.md) for the 36-table crosswalk, exact findings and evidence gates.

No physical schema shape was changed by this audit. Customer CRM/loyalty/complaints and remaining modules, SQL Server 2025 verification, whole-package Central/Branch sign-off and runtime/security/retention evidence remain open. EF Core, DbContexts, DDL and migrations remain blocked.


## 14.25 Customer CRM, Loyalty and Complaints Central/Branch physical audit — 2026-12-05

TD-49 records the ninth bounded batch of the Central/Branch physical audit: all 11 CRM/Loyalty/Complaints entries in TD-13 §3.10 have identifiable logical/physical sources across TD-22 and TD-32I. The batch reconciles Central customer/OTP authority, duplicate resolution, immutable loyalty ledger/lots, offline earning events and Central-only complaint workflows. This is source coverage, not SQL Server execution evidence.

Five findings remain open:

1. **Loyalty account/source references:** Central authoritative LoyaltyPointTransactions needs an explicit local FK to LoyaltyAccounts; Branch pending events keep the account GUID as a Central correlation. Define the typed SourceType-to-source mapping for POSInvoice, OnlineOrder, SalesReturn, Expiry and CentralAdjustment.
2. **Same-account loyalty allocations:** current separate FKs do not prove that an earning transaction belongs to the lot's account or that a redemption transaction and allocated lot belong to the same account. Decide on composite alternate keys and a LoyaltyAccountId helper on allocations, or explicitly approve transaction-only enforcement with concurrency protection.
3. **Customer/order and complaint assignment tuples:** separate CustomerId/RelatedOrderId FKs do not prove the order belongs to the customer; ComplaintActions optional assignment must belong to the same complaint. Define composite keys/FKs or atomic Application validation. Confirm one active assignment per complaint.
4. **CRM/Loyalty actor FKs:** Central actor fields in rules, duplicate resolutions, complaints and assignments need explicit auth.Users/org.Employees FK or non-FK correlation decisions.
5. **Row-local checks and rule payloads:** OTP, point lot/allocation, complaint assignment predicates need stable CHECK names. EarningRulePayload/RedemptionRulePayload need explicit serialization, schema version, size and validation contracts.

See [TD-49 — Customer CRM, Loyalty and Complaints Central/Branch Physical Audit](49-customer-crm-loyalty-physical-audit.md) for the 11-table crosswalk, exact findings and evidence gates.

No physical schema shape was changed by this audit. The current 227-entry inventory has 197 entries crosswalked in the first nine batches; 30 inventory entries remain across Operations, Maintenance, Alerts, Audit and Reporting. The global table-count reconciliation, SQL Server 2025 verification, whole-package Central/Branch sign-off and runtime/security/retention evidence remain open. EF Core, DbContexts, DDL and migrations remain blocked.


## 14.26 Operations, Maintenance, Alerts, Audit and Reporting Central/Branch physical audit — 2026-12-05

TD-50 accounts for all 25 inventory entries in TD-13 §§3.11–3.12 against TD-23 and TD-32J. Twenty-four have detailed physical table specifications; PayrollTrackingRecords remains the explicitly deferred FIN-03 placeholder with no approved columns or DDL. The batch reconciles Branch expense requests/execution, Central approval, cash deposits, maintenance assets/work logs, append-only alert delivery, audit/security history and report-run retention.

Five findings remain open:

1. **Expense approval tuple:** the Central synchronized ExpenseExecutions projection needs a composite key/FK proving ApprovedExpenseApprovalId belongs to the same ExpenseRequestId; Branch execution keeps the Central approval GUID as correlation.
2. **Maintenance tuple integrity:** define Branch-local MaintainableAssets FK and same-Branch asset tuple for MaintenanceRequests; define a same-request composite relationship from MaintenanceWorkLogs to MaintenanceAssignments.
3. **Cash deposit provenance:** decide whether Central CashDepositLines should FK to synchronized Central CashierShifts/CashDrawerReconciliations copies or retain correlation-only IDs with an explicit synchronization/validation contract.
4. **Actor FK policy:** explicitly map Central typed UserId/EmployeeId fields to auth.Users/org.Employees or document non-FK actor correlations; keep generic AuditEntries.ActorId polymorphic.
5. **Payroll placeholder:** keep PayrollTrackingRecords out of EF entities/DbSets, repositories, DDL and migrations until FIN-03 is approved and separately designed.

See [TD-50 — Operations, Maintenance, Alerts, Audit and Reporting Physical Audit](50-operations-maintenance-audit-reporting-physical-audit.md) for the 25-entry crosswalk, exact findings and evidence gates.

The current 227-entry inventory has 222 entries accounted for across the first ten batches; five Offline/Sync infrastructure entries remain. Of the 226 detailed table specifications, 221 are now crosswalked; PayrollTrackingRecords remains one inventory placeholder without a physical table definition. EF Core, DbContexts, DDL and migrations remain blocked pending the final Sync batch and global Central/Branch reconciliation.


## 14.27 Durable Messaging and Offline/Sync Central/Branch physical audit — 2026-12-05

TD-51 completes the eleventh and final bounded inventory batch. All five Offline/Sync tables in TD-13 §3.13 have logical/physical definitions in TD-10/TD-12 and operational recovery behavior in TD-11. The batch confirms MessageId vs OperationId separation, source-scoped Inbox identity, ProcessedOperations filtered uniqueness, BranchCommands transport/outcome separation, fixed checkpoint directions and atomic worker claims.

Five findings remain open:

1. **Payload JSON contracts:** JSON-designated Outbox/Inbox/ProcessedOperations/BranchCommands payload/result columns need named ISJSON checks, exact schema version, maximum size and canonical serialization. ResultPayload/OutcomePayload need explicit version selection.
2. **CHECK names and SourceSystem values:** TD-12 lists row-local predicates but not deterministic CK names; SourceSystem is tinyint without numeric mapping. Register technical code families in TD-34 or explicitly exempt them while preserving named SQL CHECKs.
3. **Lease/status/outcome pairs:** define row-local lease owner/expiry and acknowledgement/result timestamp predicates for Outbox, Inbox and BranchCommands, without confusing business rejection with transport failure.
4. **Retention/quarantine lifecycle:** define replay/idempotency retention horizons, purge/hold rules and operator remediation/replay for quarantined records. ProcessedOperations must outlive every permitted retry/manual replay horizon.
5. **TD-10 approval status:** TD-10 remains “Proposed for owner review” while TD-11/TD-12 are approved. Obtain full logical owner approval or list the exact remaining unapproved clauses; preserve BranchCommands OutcomeCode and Direction 1=C2B/2=B2C.

See [TD-51 — Durable Messaging and Offline/Sync Physical Audit](51-durable-messaging-physical-audit-2026-12-05.md) for the five-table crosswalk, exact findings and evidence gates.

The inventory reconciliation now accounts for all **227/227** TD-13 entries. There are **226** detailed table specifications; PayrollTrackingRecords remains one deferred placeholder without approved columns or physical DDL. This completes source crosswalk coverage only; all findings across TD-41–TD-51, SQL Server 2025 execution evidence and final Central/Branch owner sign-off remain open. EF Core, DbContexts, DDL and migrations remain blocked pending the global closure review.


## 14.28 Global Central/Branch physical schema reconciliation and closure ledger — 2026-12-05

TD-52 consolidates all eleven bounded audits TD-41 through TD-51. The inventory source crosswalk is complete: **227/227 TD-13 entries accounted for**, comprising **226 detailed table specifications** and one deferred `operations.PayrollTrackingRecords` placeholder without approved columns or physical table mapping. The POS audit's missing `sales.SalesInvoiceDiscountLineAllocations` entry and its two TD-14 relationships were corrected in PR #245.

The eleven batch counts reconcile exactly: 20 Identity/Access, 15 Product Catalog, 28 Procurement, 36 Inventory/Stock, 12 Pricing/Promotions, 24 POS/Sales, 15 Payments/Refunds, 36 Online/Fulfillment, 11 CRM/Loyalty, 25 Operations/Maintenance/Alerts/Audit/Reporting, and 5 Durable Messaging/Sync.

**50 findings remain open** across FK/composite-key/source identity, payload/schema-version contracts, stable CHECK/code-registry parity, lifecycle/concurrency, actor references and retention/release-scope guardrails. TD-52 groups each finding and defines the closure workstreams.

Source crosswalk completion does not mean physical schema approval. SQL Server 2025 execution evidence and explicit Central/Branch owner sign-off are still missing. EF Core entities, DbContexts, DDL and migrations remain blocked until the 50 findings are resolved or explicitly accepted as documented exceptions and the final approval gates pass.

See [TD-52 — Global Central/Branch Physical Schema Closure Ledger](52-global-central-branch-physical-schema-closure-ledger.md) for the complete 48-finding register, recommended resolution policy and EF Core readiness gate.


## 14.29 FK and composite-key closure decision proposal — 2026-12-05

TD-53 proposes a consistent disposition for the **27 FK/composite-key/typed-source findings** in TD-52 workstream A (2026-12-08: the CashDepositLines uniqueness content was re-attributed from a mislabeled F-50-05 row to F-50-03). The recommendations apply the approved Central/Branch boundary: same-database relationships use explicit local NO ACTION FKs and composite alternate keys where needed; cross-database relationships remain typed GUID correlations validated by the owning transaction/worker; Central user actors are mapped to auth.Users only when guaranteed to be Central users; Branch employee actors are validated through Branch access/session snapshots.

TD-53 identifies the schema-shape additions that require explicit owner approval before any physical document is changed, including POS batch product/unit lineage, return batch original-line identity, LoyaltyPointLotAllocations.LoyaltyAccountId, CashDepositLines.SourceBranchId, and any missing Order/Branch/Customer tuple columns. It also records shared dependencies so Product/Inventory, POS/Payments and Loyalty source mappings do not define competing keys.

This is a decision proposal only: no table, column, FK, unique index, CHECK, DDL, EF Core entity or migration is changed by TD-53. The owner must approve the target policy and each schema-shape addition before implementation PRs begin.

See [TD-53 — Central/Branch FK and Composite-Key Closure Decision Proposal](53-fk-composite-key-closure-decision-proposal.md). All 50 TD-52 findings remain open; SQL Server 2025 evidence and final Central/Branch physical sign-off remain mandatory before EF Core.


## 14.30 Procurement SupplierReturns receipt-header FK reconciliation — 2026-12-05

The owner-approved TD-53 FK policy is applied to F-43-01. `SupplierReturns.PurchaseReceiptId` is the original Branch-generated `PurchaseReceipts.PurchaseReceiptId`, preserved unchanged in the Central synchronized copy. Branch now has a local NO ACTION FK from SupplierReturns to its local PurchaseReceipts; Central has a separate local NO ACTION FK to its synchronized PurchaseReceipts copy. TD-14 §4, TD-17 §8.1 and TD-32C §§16.2–16.3/20.1 now agree. This adds no column/table and creates no cross-database FK. Existing return-line batch/receipt-line provenance and atomic quantity reservation checks remain required. The F-43-01 design ambiguity is reconciled; SQL Server 2025 positive/negative FK and delete-behavior tests remain pending, so this is not runtime evidence or final physical-schema approval.


## 14.31 Procurement payload-version and row-local CHECK reconciliation — 2026-12-05

The owner-approved TD-53 policy is applied to TD-43 F-43-02/F-43-03. `SupplierProductTerms.TermsPayload` is an optional version-1 JSON envelope (`schemaVersion`, `terms`) validated by the strict `supplier-product-terms/v1` Application schema and capped at 16 KiB. `SupplierReturnTerms.AcceptedReasons` is an optional version-1 JSON envelope with unique `acceptedReasonCodes` from TD-34 `SupplierReturnReason` (1–7), capped at 8 KiB. `PurchaseOrderRevisions.SnapshotPayload` is a version-1 immutable JSON envelope (`schemaVersion`, `purchaseOrder`, `lines`); its business `RevisionNumber` remains separate, and the payload is capped at 1 MiB. Each payload has named ISJSON and size CHECK contracts; application validation rejects malformed, unknown or unsupported versions and properties. The previously attributed `PurchaseRequestLines.ProposedAdditionalInfo` is not Procurement; it belongs to Product Catalog `ProductRequestLines` and remains tracked by F-42-03.

Stable names now cover `SupplierPayments.PaymentAmount`, `SupplierPaymentAllocations.AllocatedAmount`, `PurchaseOrders.CurrentRevisionNumber`, `PurchaseOrderRevisions.RevisionNumber` and `PurchaseOrderRevisions.SnapshotPayload`. TD-36/TD-37 are updated with exact source lines. SQL Server 2025 positive/negative CHECK/ISJSON/size tests and application-schema compatibility tests remain pending; these are design-level reconciliations, not deployed SQL evidence or final Central/Branch physical approval.


## 14.32 Inventory Branch ProductUnit and same-batch tuple reconciliation — 2026-12-05

The owner-approved TD-53 recommendations for F-44-01/F-44-02 are applied. Branch catalogue projections are mandatory: every Branch inventory ProductId references local catalog.Products and every stored ProductId/ProductUnitId pair references the exact local catalog.ProductUnits alternate key. StockReservations validates both its inventory base unit and RequestedProductUnitId; StocktakeLocks uses a local Product FK while Central stocktake IDs remain correlations. StockTransferReceiptLines now carries the authorized ProductId/ProductUnitId and validates its exact destination batch tuple.

Branch InventoryBatches exposes `AK_InventoryBatches_Batch_Product_Unit` on `(InventoryBatchId, ProductId, ProductUnitId)`. InventoryBalances and InventoryMovementLines use composite FKs to this key. StockReservationAllocations adds ProductId/ProductUnitId helper columns and composite FKs to both the same reservation tuple and exact batch tuple. This avoids cross-product allocation errors and preserves the no-cross-database-FK boundary. Transfer receipt source identity remains a unique filtered correlation; the receipt-to-batch FK is one-way to avoid a circular relationship.

TD-18, TD-14, TD-32E, TD-32L and TD-32M are reconciled. TD-44 F-44-01/F-44-02 are design-resolved; SQL Server 2025 positive/negative composite-FK and NO ACTION delete tests remain pending. No EF Core, DDL or migration is introduced, and final Central/Branch physical approval remains outstanding.


## 14.33 Inventory/Stock row-local CHECK naming reconciliation — 2026-12-05

TD-44 F-44-03 is reconciled at design level. TD-32E now defines 14 Branch row-local quantity/cost CHECK constraints; TD-32L defines 13 matching Central-projection constraints; TD-32M defines two Central stocktake snapshot constraints. The names cover positive batch original quantity, non-negative batch cost, non-negative balance buckets and the unavailable-within-on-hand limit, positive movement/reservation/allocation/quarantine/disposal/replenishment quantities, positive reservation conversion factors and exact base-unit conversion rounding, and non-negative stocktake snapshot buckets/cost. TD-36 and TD-37 carry exact source lines for all 29 definitions. Aggregate stock availability, allocation sums, disposal caps, stocktake scope totals, cumulative execution and lock overlap remain transaction/concurrency invariants. SQL Server 2025 positive/negative CHECK tests across both databases remain pending; no EF Core/DDL/migration is authorized.


## 14.34 Pricing/Promotion Branch-local FK matrix reconciliation — 2026-12-05

TD-53's approved same-database FK policy is applied to F-45-01. TD-32F §13.2 now lists the Branch-local NO ACTION FK matrix for ProductPrices, Promotions, PromotionConditions, PromotionRewards, Coupons, PromotionRedemptions, CouponRedemptions and both quota projections. Composite Product/ProductUnit relationships use the matching local catalogue tuple. Promotion/Coupon quota projections can be used only when their matching definition is present in the same active Branch publication. BranchPricingSnapshots version numbers remain publication evidence, not cross-database FKs. CustomerId, BranchId and Central IssuedByUserId remain source correlations/actor provenance in Branch; polymorphic transaction identity remains tracked separately by F-45-03. TD-14 §6 is aligned. No columns/tables were added and no cross-database FK is introduced. SQL Server 2025 positive/negative FK and NO ACTION delete-behavior tests remain pending; this is design-level reconciliation only.


## 14.35 Pricing redemption typed source and Customer FK reconciliation — 2026-12-05

TD-53's approved typed-source policy is applied to F-45-03 without adding columns or tables. POSInvoice redemption events map to Branch SalesInvoices/SalesInvoiceLines and their Central synchronized immutable history; OnlineOrder redemption events map to Central Orders/OrderLines and originate centrally. Optional PromotionRedemptions.TransactionLineId must belong to the exact source header. Central CustomerId has a nullable NO ACTION FK to crm.Customers; OnlineOrder requires equality with Orders.CustomerId, while Branch CustomerId remains a Central GUID correlation checked against the invoice snapshot when present. BranchId is authenticated source context and must be populated from the sync envelope for POS in Central; for OnlineOrder it is required and must match the order's assigned Branch. CouponRedemptions must match their linked PromotionRedemptions on transaction type, transaction ID and customer, and the Coupon must belong to the same Promotion. Separate TD-34 Promotion/Coupon TransactionType catalogues retain POSInvoice=1 and OnlineOrder=2. Unique redemption indexes include TransactionType. No generic polymorphic FK is introduced. SQL Server 2025 customer-FK, unique-index and atomic source-validation tests remain pending; this is design-level reconciliation only.


## 14.36 Branch pricing snapshot bootstrap and exactly-one lifecycle reconciliation — 2026-12-05

TD-45 F-45-02 is reconciled at design level. A newly provisioned Branch may have zero active BranchPricingSnapshots only before its first complete approved publication; price-dependent operations are blocked until bootstrap succeeds. Thereafter exactly one active snapshot must exist at every committed operational state. Each replacement publication is serialized per Branch and atomically applies the full validated projection, deactivates the previous snapshot, inserts the new active row last and commits. Failure preserves the prior active snapshot. The filtered unique index enforces at most one; the transaction protocol establishes at least one after bootstrap. Unexpected zero-active recovery requires taking the Branch out of price-dependent service until an approved publication is reapplied. TD-19 §3.3 and TD-32F §§1/9 are aligned. No schema-shape change is introduced. SQL Server 2025 bootstrap, concurrency, rollback and filtered-index tests remain pending; no EF Core/DDL/migration is authorized.


## 14.37 Pricing/Promotion row-local CHECK naming reconciliation — 2026-12-05

TD-45 F-45-04 is reconciled at design level. TD-32F §14 defines 22 deterministic named row-local CHECK constraints and exact predicates across PriceVersions, ProductPrices, PromotionVersions, Promotions, PromotionConditions, PromotionRewards, PromotionRedemptions, Coupons, PromotionUsageQuotas and CouponUsageQuotas. TD-36 and TD-37 index every exact source line. The same predicates apply to Central and the corresponding Branch projection/event copy where persisted. Cross-row effective-period overlap, reward/condition compatibility, aggregate quota caps and idempotency remain Application/transaction invariants. No columns or tables were added. SQL Server 2025 positive/negative CHECK evidence remains pending; EF Core/DDL/migrations remain blocked.


## 14.38 Pricing/Promotion actor FK and Branch provenance reconciliation — 2026-12-05

TD-45 F-45-05 is reconciled at design level. TD-32F §13.1 enumerates Central-local NO ACTION FKs for all PriceVersions, ProductPrices, PromotionVersions, Promotions and Coupons creator/approver columns, plus both quota IssuedByUserId columns. Required actor fields remain NOT NULL; optional ApprovedByUserId values are NULL until approval and reference auth.Users when populated. All populated pricing actors must be Central Employee accounts and pass Application authorization. Pricing does not accept System/Service actors; TD-32A §14.4's two nullable revocation actor representations remain the only approved System/Service exception. Branch copies retain Central actor GUIDs as provenance only, with no Branch auth.Users FK or cross-database FK. TD-14 §6 and TD-19 §5.6 are aligned. No columns/tables are added. SQL Server 2025 FK/delete-behavior and Employee-authorization tests remain pending.


## 14.39 SalesReturnDispositions inventory reference FK reconciliation — 2026-12-05

TD-46 F-46-01 is reconciled at design level. Branch `sales.SalesReturnDispositions.InventoryMovementId`, `InventoryQuarantineId` and `InventoryDisposalRequestId` have optional local NO ACTION FKs to Branch `inventory.InventoryMovements`, `InventoryQuarantines` and `InventoryDisposalRequests`. `InventoryDisposalRequestId` is the original Branch-generated request GUID preserved unchanged in Central. The Central synchronized disposition copy has a local composite NO ACTION FK `(SourceBranchId, InventoryDisposalRequestId)` to the Central inventory disposal request projection `(SourceBranchId, SourceRecordId)` from TD-32L §3.4. Central movement/quarantine projection tuples remain for F-46-02 because their Central PKs are independently generated. TD-14, TD-18, TD-20 and TD-32G are aligned. No schema-shape change or cross-database FK is introduced. Application must still validate exact disposition/return/batch/quantity lineage. SQL Server 2025 FK and delete-behavior evidence remains pending.


## 14.40 Central POS history projection FK tuple reconciliation — 2026-12-05

TD-46 F-46-02 is reconciled at design level. TD-32G §19 now lists Central-local NO ACTION composite FKs for all POS/Sales history parent-child projections, using `(SourceBranchId, original Branch parent GUID)` to the principal projection's unique `(SourceBranchId, SourceRecordId)` key. This includes invoice/line/snapshot/discount/batch issue/component issue/payment allocation/cancellation, return/line/batch allocation/inspection/disposition, inventory movement/quarantine/disposal source projections and exchange links. Central POS discount-allocation projections additionally use invoice-scoped alternate keys `(SourceBranchId, SourceRecordId, SalesInvoiceId)` on both discount and line principals, and matching three-column dependent tuples, proving both belong to the same original invoice and Branch. The Branch source GUID remains distinct from Central-generated projection PKs. No new columns/tables or cross-database FKs are introduced. F-46-05 still covers same-product/unit and exact original invoice-line provenance; F-46-06 remains open for the SalePaymentAllocations.PaymentTransactionId FK, while PaymentMethodId parity is reconciled under F-47-01. SQL Server 2025 positive/negative FK, wrong-Branch, duplicate replay and NO ACTION evidence remains pending. This does not grant EF Core/migration authorization or final physical-schema approval.

## 14.41 PaymentMethods Central/Branch local FK parity reconciliation — 2026-12-05

TD-47 F-47-01 is reconciled at design level. TD-32H §16.1–§16.2 now enumerates Central-local NO ACTION FKs from online PaymentTransactions and synchronized POS payment history, Central-owned Online Refunds and synchronized POS refund history, the Central review copy of RefundMethodExceptionRequests and RefundMethodExceptionDecisions to Central payments.PaymentMethods(PaymentMethodId). Branch POS PaymentTransactions, Branch-owned Refunds, Branch-origin RefundMethodExceptionRequests and sales.SalePaymentAllocations reference the approved Branch-local read-only PaymentMethods projection with NO ACTION; the synchronized Central SalePaymentAllocations history copy references Central PaymentMethods locally. OriginalPaymentMethodId and RefundPaymentMethodId are separate required roles; ApprovedRefundMethodId is nullable and populated only for an approved decision. The same existing PaymentMethodId is preserved in both databases. Branch PaymentMethods.PaymentProviderAccountId remains a Central correlation GUID and receives no Branch FK. No columns, tables, indexes or cross-database FKs are added. TD-14 §7/§20, TD-32G §18 and TD-32H §16 are aligned. SQL Server 2025 positive/negative FK, nullable approved-decision and NO ACTION delete tests remain pending. This is design-level closure only; EF Core, DDL, migrations and final physical-schema approval remain blocked.


## 14.42 Central PaymentReconciliationLines transaction FK reconciliation — 2026-12-05

TD-47 F-47-03 is reconciled at design level. PaymentReconciliationLines belongs to the Central provider-settlement workflow; a populated PaymentTransactionId identifies only a matched Central online PaymentTransactions row. TD-32H §16.1 now defines a nullable Central-local NO ACTION FK to PaymentTransactions(PaymentTransactionId). Unmatched, missing-in-system or unresolved provider settlement rows retain NULL and preserve ProviderTransactionReference as reconciliation evidence. Branch POS payment projections and cross-database source GUIDs are not valid targets. TD-14 §8 records the optional PaymentTransactions-to-PaymentReconciliationLines relationship. No columns, tables, indexes or code values are added or changed. SQL Server 2025 positive/negative FK, NULL unmatched-row and NO ACTION delete-behavior evidence remains pending; this is design-level closure only and does not authorize EF Core, DDL, migrations or final physical-schema approval.


## 14.44 Product, CRM and Durable Messaging payload contract reconciliation — 2026-12-08

TD-42 F-42-03, TD-48 F-48-05, TD-49 F-49-05 and TD-51 F-51-01 are reconciled at design level as the payload-contract workstream of the TD-52 phase-5 closure. `ProductRequestLines.ProposedAdditionalInfo` is an optional version-1 JSON proposal envelope (`product-request-proposal/v1`, 16 KiB) with named ISJSON/size CHECKs declared in TD-32B §15 and recorded in TD-16 §3.11. `FreeDeliveryRules.ConditionPayload` is a version-1 JSON condition envelope (`free-delivery-rule/v1`, 8 KiB); its existing IsJson CHECK is completed by a named size CHECK in TD-32I §16.1. `LoyaltyProgramRules` earning/redemption payloads are version-1 JSON envelopes (`loyalty-earn-rules/v1` and `loyalty-redemption-rules/v1`, 16 KiB each) with named ISJSON/size CHECKs, and ten CRM/Loyalty row-local CHECK names with exact predicates are declared in TD-32I §16.2–§16.3. All six durable messaging payload fields are designated JSON in TD-12 §9 with 12 named ISJSON/size CHECKs: envelope bodies are capped at 262,144 bytes under the single supported `SchemaVersion = 1`, result/outcome bodies at 65,536 bytes, and result/outcome schema versions are bound to `OperationType`/`OutcomeCode` with unchanged-bytes replay — no new column.

TD-16 and TD-22 logical rules are aligned with the physical declarations in TD-32B §15, TD-32I §16 and TD-12 §9; TD-36 §13 and TD-37 carry exact source lines for the 17 TD-32B/TD-32I declarations, while the 12 TD-12 declarations are indexed together with the remaining TD-12 CHECKs in TD-36 §16 under F-51-02 (design reconciled 2026-12-08). SQL Server 2025 positive/negative JSON, size and row-local CHECK tests remain pending; this is design-level reconciliation only and does not authorize EF Core, DDL, migrations or final physical-schema approval.


## 14.45 CHECK naming and code-registry workstream - 2026-12-08

TD-42 F-42-02, TD-48 F-48-04 and TD-51 F-51-02 are reconciled at design level as the CHECK/code-registry workstream of the TD-52 phase-5 closure. **52 new deterministic `CK_{Table}_{Rule}` names** with exact predicates and owning databases are declared: 17 Product Catalog row-local and localized-pair CHECKs in TD-32B §16 (eight row-local including the four-disjunct `CK_ProductAttributes_ValueGroup_ExactlyOne`, plus nine optional localized-pair CHECKs covering descriptions, unit labels, media alt text and the three ProductRequestLines proposal pairs); 10 Online/Fulfillment row-local CHECKs in TD-32I §17 (seven Central Online and three Branch Fulfillment); and 25 durable messaging CHECKs in TD-12 - the 12 payload ISJSON/size CHECKs of §9.2 from the payload workstream plus 13 row-local CHECKs in §10.1 (positive SchemaVersion, non-negative AttemptCount, status allowlists, positive AggregateSequence, Direction allowlist and non-negative LastAcknowledgedSequence).

Two design choices were confirmed by the owner on 2026-12-08: `SourceSystem` receives the stable mapping `1 = Central`, `2 = Branch` in TD-12 §4 (no prior numeric assignment existed) with `SourceSystem IN (1,2)` CHECKs, and `CK_PickingLines_PickedQuantity_Bounded` enforces `PickedQuantity >= 0 AND PickedQuantity <= OrderedQuantity` while shortage/overage and LineStatus transitions remain Application/transaction contracts. The five technical messaging families (`SourceSystem`, Outbox `DeliveryStatus`, Inbox `ProcessingStatus`, BranchCommand `CommandStatus`, SyncCheckpoint `Direction`) take the explicitly exempt option recorded in TD-34 §23: they are transport/runtime codes with no Domain enum, authoritative values in TD-12 §4 and named CHECKs in TD-12 §9.2/§10.1, and they are deliberately absent from TD-38/TD-39/TD-40 - the approved 208-row and 183-family parity counts and their tests are untouched, and no value was renumbered.

TD-16 §3.1/§3.4/§3.6/§3.9/§3.10/§3.11, TD-22 and TD-32K §8 now cite the assigned names; `fulfillment.DeliveryReturnInspections` has no inspected-quantity column, so that F-48-04 predicate maps to the already named `CK_SalesReturnInspections_InspectedQuantity_Positive` (TD-32G §20) with full returned-quantity coverage kept transactional. TD-36's scope is widened to include the TD-12 durable messaging baseline and its reference count is recounted to 436 across 13 documents; TD-37 grows from 391 to 443 rows. TD-42, TD-48 and TD-51 record the dispositions and updated batch lines. Cross-row caps, effective-period overlap, task cardinality, category cycles and worker state-machine transitions remain Application/transaction contracts because a row-local CHECK cannot inspect another row. SQL Server 2025 positive/negative CHECK tests remain pending; this is design-level reconciliation only and does not authorize EF Core, DDL, migrations or final physical-schema approval.

## 14.46 FK and tuple workstream - 2026-12-09

TD-41 F-41-01/F-41-03, TD-42 F-42-01, TD-48 F-48-01, TD-49 F-49-01/F-49-03/F-49-04 and TD-50 F-50-01/F-50-02/F-50-04 - ten findings - are reconciled at design level as the local-FK/composite-key/typed-source/actor workstream of the TD-52 phase-5 closure, executing the TD-53 decision proposal under the owner's approval of all five of its design recommendations on 2026-12-09. **No column, table, CHECK, index-name registry entry or database object shape is added by this workstream**: every composite key and FK uses columns already declared in TD-23/TD-18/TD-22, and no new numeric code enters TD-34/TD-36/TD-37.

The five owner-approved decisions: (1) F-41-01 `BranchEmployeeSessions` gets two composite same-snapshot local `NO ACTION` FKs `(BranchAccessSnapshotId, EmployeeId)` and `(BranchAccessSnapshotId, DeviceId)` to the membership unique keys of TD-32D §2.2/§2.4 (TD-32D §3.1/Appendix A, TD-14 §2); (2) the composite-key package on existing columns - F-49-03 `Orders (OrderId, CustomerId)` alternate key with the `CustomerComplaints` composite FK plus `ComplaintAssignments (ComplaintAssignmentId, CustomerComplaintId)` alternate key with the `ComplaintActions` composite FK, F-50-01 `ExpenseApprovals (ExpenseApprovalId, ExpenseRequestId)` alternate key with the `ExpenseExecutions` composite FK, and F-50-02 `MaintainableAssets (MaintainableAssetId, BranchId)` and `MaintenanceAssignments (MaintenanceAssignmentId, MaintenanceRequestId)` alternate keys with the `MaintenanceRequests`/`MaintenanceWorkLogs` composite FKs and the explicit Branch-local conditional asset FK (TD-22 §8, TD-23 §3.5/§6, TD-32J §13.1/§13.2, TD-14 §10); (3) one active complaint assignment per complaint is enforced by filtered unique index `UNIQUE (CustomerComplaintId) WHERE UnassignedAtUtc IS NULL`, not by a transactional rule (TD-22 §8.2, TD-32I §8.3); (4) F-49-01 records the closed `SourceType` map (`POSInvoice=1` Branch invoices and Central history, `OnlineOrder=2` Central `online.Orders`, `SalesReturn=3` Branch returns and Central copy, `Expiry=4`/`CentralAdjustment=5` internal events) with a Central-local `NO ACTION` FK `LoyaltyPointTransactions.LoyaltyAccountId` → `LoyaltyAccounts`, while `SourceTransactionId` stays a typed correlation with no polymorphic FK (TD-22 §7.3, TD-14 §9, TD-32I §8.3/§8.5); (5) the per-field actor matrix (TD-32J §13.7, 18 rows) - typed Central `UserId` actor/reviewer/user fields get Central-local `NO ACTION` FKs to `auth.Users`, `AlertRecipients.EmployeeId` gets `org.Employees`, `SecurityEvents.ActorUserId` and Branch-origin/mixed-actor fields stay documented typed correlations, `AuditEntries.ActorId` stays polymorphic, and `MaintenanceAssignments.AssignedEmployeeId`/`MaintenanceWorkLogs.TechnicianEmployeeId` are recorded as absent from the approved TD-23 column sets requiring explicit owner approval before any future addition (F-42-01 catalog actors in TD-32B §14/TD-14 §3; F-49-04 in TD-32I §8.3; F-50-04 in TD-32J §13.7/TD-14 §10).

`DeliveryReturnInspections.InventoryMovementId`/`InventoryQuarantineId` (F-48-01) are bound to the exact Branch inventory PKs with optional local `NO ACTION` FKs, recorded in TD-18 §5.1/§9.1, TD-32E Appendix A, TD-22 §11.2 and TD-32I §8.4/§8.5; no Central synchronized copy of `DeliveryReturnInspections` exists. TD-41, TD-42, TD-48, TD-49 and TD-50 record the per-finding dispositions and updated batch lines; TD-52 §2.A/§2.E/§4/§5 recount to **8 findings with no recorded disposition, 41 with design dispositions (31 design-only plus 10 with SQL Server 2025 contract evidence) and 1 release guardrail (8 + 41 + 1 = 50)**; the TD-50 batch line now records F-50-05 as a release-scope guardrail, aligning the previously documented F-50-05 discrepancy note in TD-52 §2.E. The remaining open FK/tuple items - F-41-02, F-48-02, F-48-03, F-49-02 and F-50-03 - are schema-shape/lifecycle decisions reserved for phase 5d and still require explicit owner approval. SQL Server 2025 positive/negative FK evidence remains pending for all ten findings; this is design-level reconciliation only and does not authorize EF Core, DDL, migrations or final physical-schema approval.

## 14.47 Lifecycle and retention workstream - 2026-12-09

TD-41 F-41-02, TD-48 F-48-02/F-48-03, TD-49 F-49-02, TD-50 F-50-03 and TD-51 F-51-03/F-51-04/F-51-05 - the final eight open TD-52 findings - are reconciled at design level as the lifecycle/concurrency/retention workstream of the TD-52 phase-5 closure, under the owner's approval of all eight decisions on 2026-12-09 (phase 5d).

The eight owner-approved decisions: (1) F-41-02 snapshot lifecycle - zero active snapshots is valid only during initial Branch provisioning before the first successful activation and exactly one active snapshot is required thereafter; the filtered unique index on `IsActive = 1` stays as the at-most-one guarantee and the atomic activation transaction (stage + validate + switch, TD-32D §10.2 step 5) establishes the post-activation state, with negative tests for both failure modes (TD-41, TD-32D §2.1/§10.2); (2) F-48-02 composite-key package on existing columns - alternate keys `Orders (OrderId, BranchId)` and `Orders (OrderId, CustomerId)`, `DeliveryAreas (DeliveryAreaId, DeliveryCityId)` with composite FKs from `FulfillmentTasks`, `OrderDeliveryDetails` (city/area), `OrderNotifications` and `DeliveryDisputes` (order/customer), while `OrderCancellationDecisionLines` same-order ownership (no `OrderId` column) and `DeliveryAssignments` same-Branch ownership (no `BranchId` column) remain documented atomic Application contracts with negative/concurrency tests (TD-22 §3.2/§4.3/§5.1/§5.2/§6.1/§10.2/§11.3, TD-32I §4/§8.1–§8.3/§8.5, TD-14 §8); (3) F-48-03 atomic task-creation contract - one Central transaction creates exactly the two required task rows (one Picking plus one terminal Delivery/Pickup matching `FulfillmentType`, both on the order's assigned Branch) when the paid order is accepted; required-task existence and type matching are not row-local-checkable and stay Application/transaction invariants with negative tests, with `UNIQUE (OrderId, TaskType)` and one-active-assignment semantics preserved (TD-22 §5.2, TD-32I §2.4, TD-14 §8); (4) F-49-02 schema shape - `LoyaltyPointLotAllocations.LoyaltyAccountId` new NOT NULL column, alternate keys `LoyaltyPointTransactions (LoyaltyPointTransactionId, LoyaltyAccountId)` and `LoyaltyPointLots (LoyaltyPointLotId, LoyaltyAccountId)` and two composite same-account FKs from the allocation; `EarnTransactionId`-must-be-Earn and `AllocationType` compatibility remain atomic cross-row Application contracts (TD-22 §7.4, TD-32I §4/§8.3, TD-14 §9); (5) F-50-03 schema shape - `CashDepositLines.SourceBranchId` new NOT NULL column, `CashDeposits (CashDepositId, SourceBranchId)` alternate key with the composite line FK, Central-local `NO ACTION` FKs `(SourceBranchId, CashierShiftId)` → synchronized `sales.CashierShifts (SourceBranchId, SourceRecordId)` and `(SourceBranchId, CashDrawerReconciliationId)` → synchronized `sales.CashDrawerReconciliations (SourceBranchId, SourceRecordId)`, unique `UX_CashDepositLines_CashierShiftId`/`UX_CashDepositLines_CashDrawerReconciliationId` and idempotency `UX_CashDepositLines_SourceBranchId_SourceBranchOperationId` - never a cross-database FK (TD-23 §5.1/§5.2, TD-32J §12/§13.1/§13.5, TD-14 §10); (6) F-51-03 ten deterministic row-local lease/status/outcome pairing CHECKs with exact predicates added to TD-12 §10.1 (3 OutboxMessages, 4 InboxMessages, 3 BranchCommands) while transitions, lease ownership and worker concurrency stay atomic transaction logic (TD-51, TD-12 §10.1); (7) F-51-04 retention windows in the new TD-12 §11 - Outbox terminal 90d, Inbox terminal diagnostics clearable 90d with identity/outcome retained 365d, ProcessedOperations 365d after `CompletedAtUtc` and never before the configurable (<365d) maximum replay/recovery horizon, BranchCommands terminal 180d, SyncCheckpoints permanent, quarantine evidence until remediation + 180d, plus purge ordering, legal/security holds and operator-controlled correction/replay that never changes MessageId/OperationId and never repeats a completed business effect (TD-10 §10 updated); (8) F-51-05 full owner approval of the TD-10 logical model - TD-10 status and the technical-design register now read owner-approved (2026-12-09), with the approved semantics unchanged (business rejection = `OutcomeCode` on `Acknowledged`, status code 3 reserved, Direction 1=C2B/2=B2C).

**Schema shape added by this workstream:** two owner-approved NOT NULL helper columns (`crm.LoyaltyPointLotAllocations.LoyaltyAccountId`, `operations.CashDepositLines.SourceBranchId`), the alternate keys/composite FKs/unique indexes listed above, and ten new named CHECK constraints in TD-12 §10.1 indexed in TD-36 §17/TD-37. No new numeric code family enters TD-34/TD-38/TD-39/TD-40 (messaging state codes remain exempt per TD-34 and TD-12 §10.2), no Domain class/type is introduced, and no business rule or approved decision changed. TD-52 §2.A/§2.D/§2.E/§3/§4/§5 recount to **0 findings with no recorded disposition, 49 with design dispositions (39 design-only plus 10 with SQL Server 2025 contract evidence) and 1 release guardrail (0 + 49 + 1 = 50)**; TD-12 declares 35 named CHECK constraints in total. SQL Server 2025 positive/negative evidence (tuple rejections, pairing CHECK rejections, retention/purge behavior) remains pending for all eight findings; this is design-level reconciliation only and does not authorize EF Core, DDL, migrations or final physical-schema approval.
